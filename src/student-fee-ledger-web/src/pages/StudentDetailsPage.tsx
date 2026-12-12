import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { listAllAdmissions } from '../repositories/admissionRepository'
import { listAdmissionPayments } from '../repositories/paymentRepository'
import { listAllStudents } from '../repositories/studentRepository'
import type { Admission } from '../types/admission'
import type { Payment } from '../types/payment'
import type { Student } from '../types/student'

const taka = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })

export function StudentDetailsPage() {
  const { studentId } = useParams()
  const [student, setStudent] = useState<Student | null>(null)
  const [admissions, setAdmissions] = useState<Admission[]>([])
  const [payments, setPayments] = useState<Payment[]>([])
  const [error, setError] = useState('')

  useEffect(() => {
    async function load() {
      try {
        const [students, allAdmissions] = await Promise.all([
          listAllStudents(),
          listAllAdmissions(true),
        ])
        const id = Number(studentId)
        setStudent(students.find((item) => item.studentId === id) ?? null)
        const selected = allAdmissions.filter((item) => item.studentId === id)
        setAdmissions(selected)
        const paymentLists = await Promise.all(
          selected.map((admission) => listAdmissionPayments(admission.admissionId)),
        )
        setPayments(paymentLists.flat())
      } catch (exception) {
        setError(exception instanceof Error ? exception.message : 'Unable to load student details.')
      }
    }
    void load()
  }, [studentId])

  if (error) return <section className="module-page"><div className="error-message">{error}</div></section>
  if (!student) return <section className="module-page"><p>Loading student details...</p></section>

  return (
    <section className="module-page">
      <div className="page-heading">
        <div>
          <span className="status-badge">Student details</span>
          <h1>{student.studentName}</h1>
          <p>{student.studentCode} · {student.mobile}</p>
        </div>
        <Link className="secondary-button" to="/students">Back to students</Link>
      </div>
      <div className="stat-strip">
        <span className="stat-chip">Payable: {taka.format(student.totalPayable ?? 0)} Tk</span>
        <span className="stat-chip stat-chip--active">Paid: {taka.format(student.totalPaid ?? 0)} Tk</span>
        <span className="stat-chip">Due: {taka.format(student.due ?? 0)} Tk</span>
      </div>
      {admissions.map((admission) => (
        <div className="table-card" key={admission.admissionId}>
          <h2>{admission.programName} — Admission {admission.admissionCode}</h2>
          <div className="table-wrapper"><table><thead><tr><th>Course</th><th>Fee</th><th>Discount</th><th>Payable</th></tr></thead>
            <tbody>{admission.courses.map((course) => <tr key={course.admissionCourseId}><td>{course.courseName}</td><td>{taka.format(course.feeSnapshot)} Tk</td><td>{course.discountPercent}% ({taka.format(course.discountAmount)} Tk)</td><td>{taka.format(course.payableAmount)} Tk</td></tr>)}</tbody>
          </table></div>
        </div>
      ))}
      <div className="table-card">
        <h2>Payment and reversal history</h2>
        {payments.length === 0 ? <p>No payment history.</p> : <div className="table-wrapper"><table><thead><tr><th>Receipt</th><th>Amount</th><th>Received</th><th>Status</th><th>Reversal</th></tr></thead>
          <tbody>{payments.map((payment) => <tr key={payment.paymentId}><td>{payment.receiptNumber}</td><td>{taka.format(payment.amount)} Tk</td><td>{new Date(payment.receivedAt).toLocaleString('en-GB', { timeZone: 'Asia/Dhaka' })}</td><td>{payment.isReversed ? 'Reversed' : 'Posted'}</td><td>{payment.reversalReason ?? '—'}</td></tr>)}</tbody>
        </table></div>}
      </div>
    </section>
  )
}
