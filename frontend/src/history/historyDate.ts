export function historyDate(value: string, timeZone: string) {
  try {
    return new Intl.DateTimeFormat('hr-HR', { timeZone, dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value))
  } catch (error) {
    if (!(error instanceof RangeError)) throw error
    return 'Nije dostupno'
  }
}
