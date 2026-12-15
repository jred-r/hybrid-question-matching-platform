import { useRef } from 'react'
import { Box, Button, Card, CardContent, CircularProgress, LinearProgress, Stack, Typography } from '@mui/material'
import CloudUploadOutlinedIcon from '@mui/icons-material/CloudUploadOutlined'
import LockOutlinedIcon from '@mui/icons-material/LockOutlined'
import type { Notice } from '../../types/platform'

const maximumPdfSize = 20 * 1024 * 1024

interface UploadPageProps {
  file: File | null
  isAuthenticated: boolean
  isSubmitting: boolean
  onFileChange: (file: File | null) => void
  onNotice: (notice: Notice) => void
  onSignIn: () => void
  onSubmit: () => void
}

export function UploadPage({
  file, isAuthenticated, isSubmitting, onFileChange, onNotice, onSignIn, onSubmit,
}: UploadPageProps) {
  const fileInput = useRef<HTMLInputElement>(null)

  const selectFile = (selected: File | undefined) => {
    if (!selected) return
    if (!selected.name.toLowerCase().endsWith('.pdf')) {
      onNotice({ message: 'Select a PDF file.', severity: 'error' })
      onFileChange(null)
      return
    }
    if (selected.size > maximumPdfSize) {
      onNotice({ message: 'The selected file exceeds the 20 MB limit.', severity: 'error' })
      onFileChange(null)
      return
    }
    onNotice(null)
    onFileChange(selected)
  }

  return (
    <Card className="surface-card upload-card">
      <CardContent className="panel-content">
        <Typography className="panel-title">Document Ingestion</Typography>
        <Typography className="panel-description">
          Select a PDF document (up to 20 MB) to extract questions and run repository matching.
        </Typography>

        <Box
          className="dropzone"
          onClick={() => fileInput.current?.click()}
          role="button"
          tabIndex={0}
          onKeyDown={event => {
            if (event.key === 'Enter' || event.key === ' ') fileInput.current?.click()
          }}
        >
          <input
            ref={fileInput}
            hidden
            type="file"
            accept=".pdf,application/pdf"
            onClick={event => event.stopPropagation()}
            onChange={event => selectFile(event.target.files?.[0])}
          />
          <Box className="dropzone-icon"><CloudUploadOutlinedIcon /></Box>
          <Typography className="dropzone-title">{file ? file.name : 'Drop PDF file here or click to browse'}</Typography>
          <Typography className="dropzone-caption">
            {file ? `${(file.size / (1024 * 1024)).toFixed(2)} MB · Ready for submission` : 'PDF format only · Maximum 20 MB'}
          </Typography>
        </Box>

        {isSubmitting && <LinearProgress className="upload-progress" />}

        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5} className="upload-actions">
          {file && !isSubmitting && (
            <Button variant="text" onClick={() => onFileChange(null)}>
              Clear
            </Button>
          )}
          {!isAuthenticated && (
            <Button variant="outlined" onClick={onSignIn} startIcon={<LockOutlinedIcon />}>
              Sign in as Admin
            </Button>
          )}
          <Button
            variant="contained"
            className="primary-action"
            disabled={!file || isSubmitting || !isAuthenticated}
            onClick={onSubmit}
            startIcon={isSubmitting ? <CircularProgress size={16} color="inherit" /> : undefined}
          >
            {isSubmitting ? 'Submitting…' : 'Submit document'}
          </Button>
        </Stack>
      </CardContent>
    </Card>
  )
}
