import { HashRouter, Navigate, Route, Routes } from 'react-router-dom'
import AppShell from './components/AppShell'
import SetupPage from './pages/SetupPage'
import EnrollmentPage from './pages/EnrollmentPage'
import StudentsPage from './pages/StudentsPage'
import StudentDetailsPage from './pages/StudentDetailsPage'
import CollectionPage from './pages/CollectionPage'
import DueReportPage from './pages/DueReportPage'

export default function App() {
  return (
    <HashRouter>
      <AppShell>
        <Routes>
          <Route path="/" element={<Navigate to="/enrollment" replace />} />
          <Route path="/setup" element={<SetupPage />} />
          <Route path="/enrollment" element={<EnrollmentPage />} />
          <Route path="/students" element={<StudentsPage />} />
          <Route path="/students/:studentId" element={<StudentDetailsPage />} />
          <Route path="/collection" element={<CollectionPage />} />
          <Route path="/due-report" element={<DueReportPage />} />
          <Route path="*" element={<Navigate to="/enrollment" replace />} />
        </Routes>
      </AppShell>
    </HashRouter>
  )
}
