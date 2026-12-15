import { useEffect, useState } from 'react'
import { Alert, Box, Container, CssBaseline } from '@mui/material'
import { PageHeading } from './components/PageHeading'
import { Sidebar } from './components/Sidebar'
import { TopBar } from './components/TopBar'
import { EvaluationsPage } from './features/evaluations/EvaluationsPage'
import { OverviewPage } from './features/overview/OverviewPage'
import { RepositoryPage } from './features/repository/RepositoryPage'
import { ReviewQueuePage } from './features/review/ReviewQueuePage'
import { UploadPage } from './features/upload/UploadPage'
import { useDashboardData } from './hooks/useDashboardData'
import { useDocumentUpload } from './hooks/useDocumentUpload'
import { useEntraAuth } from './hooks/useEntraAuth'
import { useReviewQueue } from './hooks/useReviewQueue'
import { getErrorMessage } from './utils/getErrorMessage'
import type { Notice, Page } from './types/platform'
import './App.css'

function App() {
  const [page, setPage] = useState<Page>('Overview')
  const [mobileOpen, setMobileOpen] = useState(false)
  const [notice, setNotice] = useState<Notice>(null)
  const dashboard = useDashboardData()
  const auth = useEntraAuth()
  const upload = useDocumentUpload(auth.getAccessToken)
  const reviews = useReviewQueue(auth.getAccessToken)
  const refreshReviewQueue = reviews.refresh

  useEffect(() => {
    if (page === 'Review Queue' && auth.isAuthenticated)
      void refreshReviewQueue()
  }, [auth.isAuthenticated, page, refreshReviewQueue])

  const navigate = (nextPage: Page) => {
    setPage(nextPage)
    setMobileOpen(false)
    setNotice(null)
  }

  const signIn = async () => {
    try {
      await auth.signIn()
      setNotice({ message: 'Signed in. Admin access is required for protected operations.', severity: 'success' })
    } catch (error) {
      setNotice({ message: getErrorMessage(error), severity: 'error' })
    }
  }

  const signOut = async () => {
    try {
      await auth.signOut()
      setNotice({ message: 'You are signed out.', severity: 'info' })
    } catch (error) {
      setNotice({ message: getErrorMessage(error), severity: 'error' })
    }
  }

  const submitUpload = async () => {
    try {
      const job = await upload.submit()
      setNotice({ message: `Job ${job.id} is ${job.status}.`, severity: 'success' })
    } catch (error) {
      setNotice({ message: getErrorMessage(error), severity: 'error' })
    }
  }

  const decideReview = async (id: string, status: 'Approved' | 'Rejected') => {
    try {
      await reviews.decide(id, status)
      setNotice({ message: `Review marked ${status.toLowerCase()}.`, severity: 'success' })
    } catch (error) {
      setNotice({ message: getErrorMessage(error), severity: 'error' })
    }
  }

  return (
    <Box className="app-shell">
      <CssBaseline />
      <Sidebar
        apiStatus={dashboard.apiStatus}
        mobileOpen={mobileOpen}
        onMobileClose={() => setMobileOpen(false)}
        onNavigate={navigate}
        page={page}
        reviewCount={dashboard.analytics?.review ?? 0}
      />
      <Box className="app-main">
        <TopBar
          accountName={auth.accountName}
          isAuthenticated={auth.isAuthenticated}
          onMenu={() => setMobileOpen(true)}
          onSignIn={() => void signIn()}
          onSignOut={() => void signOut()}
          page={page}
        />
        <Container maxWidth="xl" className="page-container">
          {notice && (
            <Alert severity={notice.severity} onClose={() => setNotice(null)} className="page-alert">
              {notice.message}
            </Alert>
          )}
          <PageHeading page={page} onNewUpload={() => navigate('Upload')} />

          {page === 'Overview' && (
            <OverviewPage
              analytics={dashboard.analytics}
              apiStatus={dashboard.apiStatus}
              onNavigate={navigate}
              questionTotal={dashboard.questionTotal}
              questions={dashboard.questions}
            />
          )}
          {page === 'Upload' && (
            <UploadPage
              file={upload.file}
              isAuthenticated={auth.isAuthenticated}
              isSubmitting={upload.isSubmitting}
              onFileChange={upload.setFile}
              onNotice={setNotice}
              onSignIn={() => void signIn()}
              onSubmit={() => void submitUpload()}
            />
          )}
          {page === 'Repository' && <RepositoryPage questions={dashboard.questions} />}
          {page === 'Review Queue' && (
            <ReviewQueuePage
              error={reviews.error}
              isAuthenticated={auth.isAuthenticated}
              isLoading={reviews.isLoading}
              items={reviews.items}
              onDecision={(id, status) => void decideReview(id, status)}
              onRefresh={() => void reviews.refresh()}
              onSignIn={() => void signIn()}
            />
          )}
          {page === 'Evaluations' && <EvaluationsPage onNavigate={navigate} />}
        </Container>
      </Box>
    </Box>
  )
}

export default App
