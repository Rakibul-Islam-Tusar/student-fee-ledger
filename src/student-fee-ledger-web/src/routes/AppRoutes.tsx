import { Navigate, Route, Routes } from 'react-router-dom'
import { AppLayout } from '../layouts/AppLayout'
import { AdmissionManagementPage } from '../pages/AdmissionManagementPage'
import { BranchManagementPage } from '../pages/BranchManagementPage'
import { CourseManagementPage } from '../pages/CourseManagementPage'
import { CollectionReportPage } from '../pages/CollectionReportPage'
import { HomePage } from '../pages/HomePage'
import { PaymentManagementPage } from '../pages/PaymentManagementPage'
import { ProgramManagementPage } from '../pages/ProgramManagementPage'
import { StudentManagementPage } from '../pages/StudentManagementPage'
import { StudentDetailsPage } from '../pages/StudentDetailsPage'

export function AppRoutes() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route index element={<HomePage />} />
        <Route path="branches" element={<BranchManagementPage />} />
        <Route path="programs" element={<ProgramManagementPage />} />
        <Route path="courses" element={<CourseManagementPage />} />
        <Route path="students" element={<StudentManagementPage />} />
        <Route path="students/:studentId" element={<StudentDetailsPage />} />
        <Route path="admissions" element={<AdmissionManagementPage />} />
        <Route path="payments" element={<PaymentManagementPage />} />
        <Route path="collections" element={<CollectionReportPage />} />
        <Route
          path="admissions/:admissionId/payments"
          element={<PaymentManagementPage />}
        />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}
