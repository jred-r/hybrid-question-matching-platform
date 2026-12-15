import {
  Alert, Box, Button, Card, CardContent, CircularProgress, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography,
} from '@mui/material'
import CheckCircleOutlinedIcon from '@mui/icons-material/CheckCircleOutlined'
import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'
import { LockedState } from '../../components/LockedState'
import type { ReviewItem } from '../../types/platform'

interface ReviewQueuePageProps {
  error: string
  isAuthenticated: boolean
  isLoading: boolean
  items: ReviewItem[]
  onDecision: (id: string, status: 'Approved' | 'Rejected') => void
  onRefresh: () => void
  onSignIn: () => void
}

export function ReviewQueuePage({
  error, isAuthenticated, isLoading, items, onDecision, onRefresh, onSignIn,
}: ReviewQueuePageProps) {
  return (
    <Card className="surface-card repository-page">
      <CardContent className="panel-content">
        <Box className="panel-heading">
          <Box>
            <Typography className="panel-title">Pending Decisions</Typography>
            <Typography className="panel-meta">
              {isAuthenticated ? `${items.length} awaiting review` : 'Authentication required'}
            </Typography>
          </Box>
          <Button
            variant="outlined"
            size="small"
            startIcon={<RefreshRoundedIcon />}
            onClick={onRefresh}
            disabled={!isAuthenticated || isLoading}
          >
            Refresh
          </Button>
        </Box>

        {!isAuthenticated ? (
          <LockedState onSignIn={onSignIn} />
        ) : isLoading ? (
          <Box className="empty-state"><CircularProgress size={20} /><Typography>Loading review queue…</Typography></Box>
        ) : error ? (
          <Alert severity="error">{error}</Alert>
        ) : items.length === 0 ? (
          <Box className="empty-state"><CheckCircleOutlinedIcon /><Typography>No pending items in the review queue.</Typography></Box>
        ) : (
          <Table size="small" className="enterprise-table">
            <TableHead>
              <TableRow>
                <TableCell>Match Result ID</TableCell>
                <TableCell width={160}>Created</TableCell>
                <TableCell align="right" width={200}>Action</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {items.map(item => (
                <TableRow key={item.id} hover>
                  <TableCell className="table-mono-cell">{item.matchResultId}</TableCell>
                  <TableCell className="table-secondary-cell">
                    {new Date(item.createdAt).toLocaleDateString()}
                  </TableCell>
                  <TableCell align="right">
                    <Stack direction="row" spacing={1} sx={{ justifyContent: 'flex-end' }}>
                      <Button size="small" variant="outlined" color="inherit" onClick={() => onDecision(item.id, 'Rejected')}>
                        Reject
                      </Button>
                      <Button size="small" variant="contained" className="compact-primary-action" onClick={() => onDecision(item.id, 'Approved')}>
                        Approve
                      </Button>
                    </Stack>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
      </CardContent>
    </Card>
  )
}
