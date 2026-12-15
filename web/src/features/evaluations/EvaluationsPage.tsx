import { Box, Button, Card, CardContent, Typography } from '@mui/material'
import ScienceOutlinedIcon from '@mui/icons-material/ScienceOutlined'
import type { Page } from '../../types/platform'

export function EvaluationsPage({ onNavigate }: { onNavigate: (page: Page) => void }) {
  return (
    <Card className="surface-card evaluation-card">
      <CardContent className="evaluation-content">
        <Box className="evaluation-icon"><ScienceOutlinedIcon /></Box>
        <Typography className="evaluation-title">No benchmark dataset configured</Typography>
        <Typography className="evaluation-copy">
          Configure a labeled evaluation dataset to measure precision, recall, F1, and Top-1 accuracy across matching weights.
        </Typography>
        <Button variant="outlined" onClick={() => onNavigate('Repository')}>
          Browse Repository
        </Button>
      </CardContent>
    </Card>
  )
}
