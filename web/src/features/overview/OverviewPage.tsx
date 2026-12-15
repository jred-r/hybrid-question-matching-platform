import {
  Box, Button, Card, CardContent, Chip, Table, TableBody, TableCell, TableHead, TableRow, Typography,
} from '@mui/material'
import ArrowForwardRoundedIcon from '@mui/icons-material/ArrowForwardRounded'
import CheckCircleOutlinedIcon from '@mui/icons-material/CheckCircleOutlined'
import DescriptionOutlinedIcon from '@mui/icons-material/DescriptionOutlined'
import FactCheckOutlinedIcon from '@mui/icons-material/FactCheckOutlined'
import QueryStatsOutlinedIcon from '@mui/icons-material/QueryStatsOutlined'
import StorageOutlinedIcon from '@mui/icons-material/StorageOutlined'
import { MetricCard } from '../../components/MetricCard'
import type { Analytics, ApiStatus, Page, Question } from '../../types/platform'

interface OverviewPageProps {
  analytics: Analytics | null
  apiStatus: ApiStatus
  onNavigate: (page: Page) => void
  questionTotal: number
  questions: Question[]
}

export function OverviewPage({
  analytics, apiStatus, onNavigate, questionTotal, questions,
}: OverviewPageProps) {
  const averageScore = analytics && analytics.matches > 0
    ? `${Math.round(Math.max(0, Math.min(1, analytics.averageConfidenceScore)) * 100)}%`
    : '—'

  return (
    <Box className="overview-stack">
      <Box className="metric-grid">
        <MetricCard
          label="Documents submitted"
          value={analytics ? analytics.jobs.toLocaleString() : '—'}
          icon={<DescriptionOutlinedIcon />}
          color="blue"
        />
        <MetricCard
          label="Questions processed"
          value={analytics ? analytics.matches.toLocaleString() : '—'}
          icon={<QueryStatsOutlinedIcon />}
          color="violet"
        />
        <MetricCard
          label="Pending review"
          value={analytics ? analytics.review.toLocaleString() : '—'}
          icon={<FactCheckOutlinedIcon />}
          color="amber"
        />
        <MetricCard
          label="Average match score"
          value={averageScore}
          icon={<CheckCircleOutlinedIcon />}
          color="green"
        />
      </Box>

      <Card className="surface-card">
        <CardContent className="panel-content">
          <Box className="panel-heading">
            <Box className="panel-title-group">
              <Typography className="panel-title">Question Repository</Typography>
              <Chip label={`${questionTotal} total`} size="small" className="soft-chip" />
            </Box>
            <Button
              className="text-action"
              endIcon={<ArrowForwardRoundedIcon />}
              onClick={() => onNavigate('Repository')}
            >
              View all
            </Button>
          </Box>

          {questions.length === 0 ? (
            <Box className="empty-state">
              <StorageOutlinedIcon />
              <Typography>
                {apiStatus === 'Unavailable'
                  ? 'API unavailable. Connect to the backend to load repository questions.'
                  : 'No repository questions indexed yet.'}
              </Typography>
            </Box>
          ) : (
            <Table size="small" className="enterprise-table">
              <TableHead>
                <TableRow>
                  <TableCell>Question</TableCell>
                  <TableCell width={180}>Category</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {questions.slice(0, 8).map(question => (
                  <TableRow key={question.id} hover>
                    <TableCell className="table-primary-cell">{question.text}</TableCell>
                    <TableCell className="table-secondary-cell">{question.category ?? 'Uncategorized'}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
        </CardContent>
      </Card>
    </Box>
  )
}
