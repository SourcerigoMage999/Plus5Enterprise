using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonSessions;
using Plus5.Domain.Identity;
using Plus5.Domain.LessonSessions;
using Plus5.Infrastructure.LessonSessions;
using Plus5.Infrastructure.Persistence;

namespace Plus5.Api.Tests.LessonSessions;

public sealed partial class LessonSessionRuntimeTests
{
    [Theory]
    [InlineData(2026, 3, 29, 23)]
    [InlineData(2026, 10, 25, 25)]
    public void LessonHistoryDateRangesUseZagrebDstBoundaries(int year, int month, int day, int hours)
    {
        var date = new DateOnly(year, month, day);
        var start = LessonHistoryScope.ToUtc(date);
        var end = LessonHistoryScope.ToUtc(date.AddDays(1));
        Assert.Equal(hours, (end - start).TotalHours);
        Assert.Equal(date.AddDays(-1), LessonHistoryScope.Today(start.AddTicks(-1)));
        Assert.Equal(date, LessonHistoryScope.Today(start));
        Assert.Equal(date, LessonHistoryScope.Today(end.AddTicks(-1)));
        Assert.Equal(date.AddDays(1), LessonHistoryScope.Today(end));
    }

    [LocalSqlFact]
    public async Task LessonHistoryScopesTerminalRowsAndPagesExactSnapshotsWithoutDeferredLeaks()
    {
        var (options, databaseName) = CreateDatabase();
        var token = CancellationToken.None;
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync(token);
            var teacher = new UserAccount(Guid.NewGuid(), "history@example.test", "HISTORY@EXAMPLE.TEST", Now);
            var fixture = await SetupLiveSummaryFixtureAsync(db, teacher);
            var closure = CreateClosure(db);
            var completed = await CloseForHistoryAsync(db, teacher.Id, fixture.SessionId);
            var original = await db.LessonSessions.AsNoTracking().SingleAsync(item => item.Id == fixture.SessionId, token);
            var plan = await db.LessonPlans.AsNoTracking().SingleAsync(item => item.Id == original.LessonPlanId, token);
            var second = new LessonSession(Guid.NewGuid(), teacher.Id, plan.Id, plan.CurrentReadyVersionId!.Value,
                null, null, plan.GroupId, original.StartedAtUtc);
            db.LessonSessions.Add(second);
            await db.SaveChangesAsync(token);
            var secondReceipt = await CloseForHistoryAsync(db, teacher.Id, second.Id);
            var voided = await closure.VoidAsync(teacher.Id, second.Id,
                new(Guid.NewGuid(), secondReceipt.Revision, "Pogrešno evidentiran probni sat", true, true), token);
            Assert.Equal(LessonClosureFailure.None, voided.Failure);
            var active = await new EfLessonSessionService(db).StartAsync(teacher.Id, plan.Id, plan.CurrentReadyVersionId.Value,
                null, Guid.NewGuid(), token);
            Assert.NotNull(active.View);

            var history = new EfLessonHistoryQuery(db, new SummaryClock(original.StartedAtUtc));
            async Task<LessonHistoryPage> ReadAsync(LessonHistoryFilter filter) =>
                Assert.IsType<LessonHistoryPage>((await history.ReadAsync(teacher.Id, filter, token)).Value);
            var first = await ReadAsync(new(PageSize: 1));
            Assert.NotNull(first.NextCursor);
            var next = await ReadAsync(new(PageSize: 1, Cursor: first.NextCursor));
            Assert.Null(next.NextCursor);
            var rows = first.Items.Concat(next.Items).ToArray();
            Assert.Equal(2, rows.Select(row => row.LessonSessionId).Distinct().Count());
            Assert.Equal(2, first.TotalCount);
            Assert.Equal(1, first.Overview.Completed);
            Assert.Equal(1, first.Overview.PartiallyAchieved);
            var oldest = await ReadAsync(new(PageSize: 1, OldestFirst: true));
            Assert.Equal(next.Items[0].LessonSessionId, oldest.Items[0].LessonSessionId);
            Assert.Equal(LessonHistoryFailure.Invalid, (await history.ReadAsync(teacher.Id,
                new(Status: "Voided", PageSize: 1, Cursor: first.NextCursor), token)).Failure);

            var recorded = Assert.Single(rows, row => row.Status == "Completed");
            Assert.Equal(fixture.BaselineId, recorded.LessonPlanVersionId);
            Assert.Equal("HiddenPendingFeedback", recorded.Accuracy.Status);
            var json = JsonSerializer.Serialize(recorded, JsonSerializerOptions.Web);
            Assert.DoesNotContain("correctCount", json, StringComparison.Ordinal);
            Assert.DoesNotContain("evaluatedCount", json, StringComparison.Ordinal);
            Assert.DoesNotContain("percent", json, StringComparison.Ordinal);
            Assert.DoesNotContain("privatna bilješka", json, StringComparison.Ordinal);
            Assert.Equal("NotApplicable", Assert.Single(rows, row => row.Status == "Voided").Accuracy.Status);

            var formerStudent = await db.LessonSessionParticipants.AsNoTracking().Where(item => item.Id == fixture.NonSubmitterId)
                .Select(item => item.StudentId).SingleAsync(token);
            var newStudent = await db.Students.AsNoTracking().Where(item => item.FirstName == "Novi").Select(item => item.Id).SingleAsync(token);
            var studentRow = Assert.Single((await ReadAsync(new(StudentId: formerStudent))).Items);
            Assert.True(studentRow.IsGroup && studentRow.ParticipantAccuracy);
            Assert.Equal("NotAvailable", studentRow.Accuracy.Status);
            Assert.Empty((await ReadAsync(new(StudentId: newStudent))).Items);
            Assert.Single((await ReadAsync(new(Search: "Vježba A", MaterialVersionId: fixture.FirstMaterialId,
                HasDifficulty: true, HasHomeworkSuggestion: true, HasFollowUp: true, Kind: "Group"))).Items);
            Assert.Empty((await ReadAsync(new(MaterialVersionId: fixture.UnusedMaterialId))).Items);
            var materials = await history.OptionsAsync(teacher.Id, "Material", "Vježba", null, token);
            Assert.Equal(2, materials.Value!.Count);
            Assert.NotEmpty((await history.OptionsAsync(teacher.Id, "Topic", "Tenses", null, token)).Value!);
            Assert.Equal(formerStudent, Assert.Single((await history.OptionsAsync(teacher.Id, "Student", null, formerStudent, token)).Value!).Id);
            Assert.Single((await history.OptionsAsync(teacher.Id, "Group", null, null, token)).Value!);
            Assert.Equal(LessonHistoryFailure.None, (await history.OptionsAsync(teacher.Id, "Program", null, null, token)).Failure);
            Assert.Equal(LessonHistoryFailure.None, (await history.OptionsAsync(teacher.Id, "Grade", null, null, token)).Failure);

            var today = LessonHistoryScope.Today(original.StartedAtUtc);
            Assert.Equal(2, (await ReadAsync(new(From: today, Through: today))).TotalCount);
            Assert.Equal(0, (await ReadAsync(new(From: today.AddDays(1)))).TotalCount);
            Assert.Empty((await history.ReadAsync(Guid.NewGuid(), new(), token)).Value!.Items);
            Assert.Equal(LessonHistoryFailure.NotFound, (await history.ReadAsync(Guid.NewGuid(), new(StudentId: formerStudent), token)).Failure);
            Assert.Equal(completed.Revision, await db.LessonSessions.AsNoTracking().Where(item => item.Id == fixture.SessionId)
                .Select(item => item.Revision).SingleAsync(token));
        }
        finally { await DeleteDatabase(options, databaseName); }
    }

    private static async Task<LessonClosureReceipt> CloseForHistoryAsync(Plus5DbContext db, Guid teacherId, Guid sessionId)
    {
        var token = CancellationToken.None;
        var view = Assert.IsType<LessonSessionView>((await new EfLessonSessionService(db).GetAsync(teacherId, sessionId, token)).View);
        var revision = view.Revision;
        var runtime = new EfActivityRuntimeService(db);
        foreach (var activity in view.Activities.Where(item => item.Status is "Pending" or "InProgress" or "Paused"))
        {
            var result = await runtime.TransitionAsync(teacherId, sessionId, activity.Id,
                activity.Status == "Pending" ? ActivityTransitionAction.Skip : ActivityTransitionAction.Partial,
                null, null, "Nastaviti poslije", Guid.NewGuid(), revision, token);
            Assert.Equal(ActivityRuntimeFailure.None, result.Failure);
            revision = result.Revision!.Value;
        }

        var closure = CreateClosure(db);
        var receipt = await closure.CompleteAsync(teacherId, sessionId, new(Guid.NewGuid(), revision, true,
            "PartiallyAchieved", true, [], "privatna bilješka", "Usporediti dva primjera", "Ponoviti uvod", "Dodatna vježba"), token);
        return Assert.IsType<LessonClosureReceipt>(receipt.Value);
    }
}
