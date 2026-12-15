import { Box, Button, Typography } from '@mui/material'
import UploadFileOutlinedIcon from '@mui/icons-material/UploadFileOutlined'
import type { Page } from '../types/platform'

const headings: Record<Page, { title: string; subtitle: string }> = {
  Overview: {
    title: 'Overview',
    subtitle: 'Operational metrics and repository summary.',
  },
  Upload: {
    title: 'Upload Document',
    subtitle: 'Submit a PDF to extract and match questions.',
  },
  Repository: {
    title: 'Question Repository',
    subtitle: 'Indexed reference questions used for matching.',
  },
  'Review Queue': {
    title: 'Review Queue',
    subtitle: 'Low-confidence matches awaiting administrator decision.',
  },
  Evaluations: {
    title: 'Evaluations',
    subtitle: 'Benchmark runs and matching quality metrics.',
  },
}

interface PageHeadingProps {
  onNewUpload: () => void
  page: Page
}

export function PageHeading({ onNewUpload, page }: PageHeadingProps) {
  const { title, subtitle } = headings[page]
  return (
    <Box className="page-heading">
      <Box>
        <Typography component="h1" className="page-title">{title}</Typography>
        <Typography className="page-subtitle">{subtitle}</Typography>
      </Box>
      {page !== 'Upload' && (
        <Button
          className="primary-action"
          variant="contained"
          startIcon={<UploadFileOutlinedIcon />}
          onClick={onNewUpload}
        >
          Upload PDF
        </Button>
      )}
    </Box>
  )
}
