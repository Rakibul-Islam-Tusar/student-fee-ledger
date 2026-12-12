export type DashboardDailyPoint = {
  date: string
  admissionCount: number
  paymentAmount: number
}

export type Dashboard = {
  asOfDate: string
  activeStudentCount: number
  activeCourseCount: number
  activeProgramCount: number
  activeAdmissionCount: number
  dueAdmissionCount: number
  fullyPaidAdmissionCount: number
  totalOutstandingDue: number
  todayAdmissionCollection: number
  todayPreviousDueCollection: number
  todayTotalCollection: number
  dailyPoints: DashboardDailyPoint[]
}
