import { Route, Routes } from 'react-router'
import { AppShell } from './AppShell.tsx'
import { FoundationPage, NotFoundPage } from './FoundationPage.tsx'
import { navigationItems } from './navigation.ts'
import { AccountSecurityPage } from '../auth/AccountSecurityPage.tsx'
import { AuthBoundaryNavigation, ProtectedRoute } from '../auth/AuthContext.tsx'
import { AccessDeniedPage, ForgotPasswordPage, LoginPage, RegisterPage, ResetPasswordPage, SessionExpiredPage, VerifyEmailPage } from '../auth/AuthPages.tsx'
import { StudentListPage } from '../students/StudentListPage.tsx'
import { StudentCreatePage } from '../students/StudentCreatePage.tsx'
import { StudentDossierPage } from '../students/StudentDossierPage.tsx'
import { StudentEditPage } from '../students/StudentEditPage.tsx'
import { StudentReadinessPage } from '../students/StudentReadinessPage.tsx'
import { StudentKnowledgePage } from '../students/StudentKnowledgePage.tsx'
import { GroupListPage } from '../groups/GroupListPage.tsx'
import { GroupCreatePage } from '../groups/GroupCreatePage.tsx'
import { GroupEditPage } from '../groups/GroupEditPage.tsx'
import { ScheduleCalendarPage } from '../schedule/ScheduleCalendarPage.tsx'
import { ScheduleSessionDetailPage } from '../schedule/ScheduleSessionDetailPage.tsx'
import { ScheduleCreatePage } from '../schedule/ScheduleCreatePage.tsx'
import { ScheduleEditPage } from '../schedule/ScheduleEditPage.tsx'
import { MaterialLibraryPage } from '../materials/MaterialLibraryPage.tsx'
import { MaterialDetailPage } from '../materials/MaterialDetailPage.tsx'
import { MaterialImportPage } from '../materials/MaterialImportPage.tsx'
import { MaterialEditPage } from '../materials/MaterialEditPage.tsx'
import { MaterialSharingPage } from '../materials/MaterialSharingPage.tsx'
import { PresentationEditorPage } from '../materials/PresentationEditorPage.tsx'
import { PresentationReviewPage } from '../materials/PresentationReviewPage.tsx'
import { DashboardPage } from '../dashboard/DashboardPage.tsx'
import { LessonGoalSelectionPage } from '../lessonPlanning/LessonGoalSelectionPage.tsx'
import { LessonStructurePage } from '../lessonPlanning/LessonStructurePage.tsx'
import { LessonPlanEditorPage } from '../lessonPlanning/LessonPlanEditorPage.tsx'
import { LessonActivitySelectionPage } from '../lessonPlanning/LessonActivitySelectionPage.tsx'
import { LessonActivityDetailPage } from '../lessonPlanning/LessonActivityDetailPage.tsx'
import { LessonPlanConfirmationPage } from '../lessonPlanning/LessonPlanConfirmationPage.tsx'
import { BoardLandingPage } from '../board/BoardLandingPage.tsx'
import { TeacherBoardPage } from '../board/TeacherBoardPage.tsx'
import { StudentDiagnosticPage } from '../board/StudentDiagnosticPage.tsx'
import { LiveLessonSummaryPage } from '../board/LiveLessonSummaryPage.tsx'
import { LessonClosurePage, LessonClosureRecordPage } from '../board/LessonClosurePage.tsx'
import { HomeworkEditorPage } from '../homework/HomeworkEditorPage.tsx'
import { HomeworkPage } from '../homework/HomeworkPage.tsx'
import { LessonHistoryPage } from '../history/LessonHistoryPage.tsx'
import { LessonHistoryDetailPage } from '../history/LessonHistoryDetailPage.tsx'

const moduleItems = navigationItems.slice(1).filter((item) => item.id !== 'students' && item.id !== 'schedule' && item.id !== 'materials' && item.id !== 'lesson-plans' && item.id !== 'board' && item.id !== 'homework')

export function AppRoutes() {
  return (
    <>
      <AuthBoundaryNavigation />
      <Routes>
        <Route path="auth/login" element={<LoginPage />} />
        <Route path="auth/register" element={<RegisterPage />} />
        <Route path="auth/verify-email" element={<VerifyEmailPage />} />
        <Route path="auth/forgot-password" element={<ForgotPasswordPage />} />
        <Route path="auth/reset-password" element={<ResetPasswordPage />} />
        <Route path="auth/session-expired" element={<SessionExpiredPage />} />
        <Route path="auth/access-denied" element={<AccessDeniedPage />} />
        <Route element={<ProtectedRoute><AppShell /></ProtectedRoute>}>
          <Route index element={<DashboardPage />} />
          <Route path="students" element={<StudentListPage />} />
          <Route path="students/new" element={<StudentCreatePage />} />
          <Route path="students/groups" element={<GroupListPage />} />
          <Route path="students/groups/new" element={<GroupCreatePage />} />
          <Route path="students/groups/:groupId/edit" element={<GroupEditPage />} />
          <Route path="students/:studentId" element={<StudentDossierPage />} />
          <Route path="students/:studentId/readiness" element={<StudentReadinessPage />} />
          <Route path="students/:studentId/knowledge" element={<StudentKnowledgePage />} />
          <Route path="students/:studentId/edit" element={<StudentEditPage />} />
          <Route path="schedule" element={<ScheduleCalendarPage />} />
          <Route path="schedule/new" element={<ScheduleCreatePage />} />
          <Route path="schedule/:sessionId/edit" element={<ScheduleEditPage />} />
          <Route path="schedule/:sessionId" element={<ScheduleSessionDetailPage />} />
          <Route path="materials" element={<MaterialLibraryPage />} />
          <Route path="materials/import" element={<MaterialImportPage />} />
          <Route path="materials/:materialId/edit" element={<MaterialEditPage />} />
          <Route path="materials/:materialId/sharing" element={<MaterialSharingPage />} />
          <Route path="materials/:materialId/presentation" element={<PresentationEditorPage />} />
          <Route path="materials/:materialId/presentation/review" element={<PresentationReviewPage />} />
          <Route path="materials/:materialId" element={<MaterialDetailPage />} />
          <Route path="lesson-plans" element={<LessonGoalSelectionPage />} />
          <Route path="lesson-plans/:lessonPlanId/structure" element={<LessonStructurePage />} />
          <Route path="lesson-plans/:lessonPlanId/editor" element={<LessonPlanEditorPage />} />
          <Route path="lesson-plans/:lessonPlanId/activities/:activityId" element={<LessonActivityDetailPage />} />
          <Route path="lesson-plans/:lessonPlanId/activity-selection" element={<LessonActivitySelectionPage />} />
          <Route path="lesson-plans/:lessonPlanId/confirmation" element={<LessonPlanConfirmationPage />} />
          <Route path="board" element={<BoardLandingPage />} />
          <Route path="homework" element={<HomeworkPage />} />
          <Route path="homework/new" element={<HomeworkEditorPage />} />
          <Route path="homework/:assignmentId/edit" element={<HomeworkEditorPage />} />
          <Route path="history" element={<LessonHistoryPage />} />
          <Route path="history/:lessonSessionId" element={<LessonHistoryDetailPage />} />
          <Route path="board/sessions/:lessonSessionId" element={<TeacherBoardPage />} />
          <Route path="board/sessions/:lessonSessionId/live-summary" element={<LiveLessonSummaryPage />} />
          <Route path="board/sessions/:lessonSessionId/closure" element={<LessonClosurePage />} />
          <Route path="board/sessions/:lessonSessionId/closure-record" element={<LessonClosureRecordPage />} />
          <Route path="board/sessions/:lessonSessionId/participants/:participantId/diagnostic" element={<StudentDiagnosticPage />} />
          {moduleItems.map((item) => (
            <Route
              key={item.id}
              path={item.path.slice(1)}
              element={<FoundationPage title={item.label} />}
            />
          ))}
          <Route path="account/security" element={<AccountSecurityPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </>
  )
}
