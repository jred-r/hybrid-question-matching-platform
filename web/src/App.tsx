import { useState } from 'react'
import {
  AppBar, Box, Button, Card, CardContent, Chip, Container, CssBaseline,
  Drawer, List, ListItemButton, ListItemIcon, ListItemText, Stack,
  Toolbar, Typography, TextField, LinearProgress, Alert
} from '@mui/material'
import DashboardIcon from '@mui/icons-material/Dashboard'
import UploadIcon from '@mui/icons-material/Upload'
import QueueIcon from '@mui/icons-material/FactCheck'
import ScienceIcon from '@mui/icons-material/Science'
import StorageIcon from '@mui/icons-material/Storage'
import axios from 'axios'
import './App.css'

const drawerWidth = 220

const navigation = [
  { label: 'Dashboard', icon: <DashboardIcon /> },
  { label: 'Upload', icon: <UploadIcon /> },
  { label: 'Repository', icon: <StorageIcon /> },
  { label: 'Review Queue', icon: <QueueIcon /> },
  { label: 'Evaluations', icon: <ScienceIcon /> },
]

function App() {
  const [page, setPage] = useState('Dashboard')
  const [file, setFile] = useState<File | null>(null)
  const [busy, setBusy] = useState(false)
  const [notice, setNotice] = useState('')

  const upload = async () => {
    if (!file) return
    setBusy(true)
    setNotice('')
    const form = new FormData()
    form.append('file', file)
    try {
      const response = await axios.post('/api/v1/jobs', form)
      setNotice(`Job ${response.data.id} completed. ${response.data.extractedQuestionCount} questions processed.`)
    } catch {
      setNotice('Upload failed. Confirm the API is running.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <Box sx={{ display: 'flex', minHeight: '100vh', bgcolor: '#f4f7fb' }}>
      <CssBaseline />
      <Drawer variant="permanent" sx={{ width: drawerWidth, '& .MuiDrawer-paper': { width: drawerWidth, boxSizing: 'border-box' } }}>
        <Toolbar>
          <Typography variant="subtitle1" sx={{ fontWeight: 800 }}>HQMP</Typography>
        </Toolbar>
        <List>
          {navigation.map(item => (
            <ListItemButton key={item.label} selected={page === item.label} onClick={() => setPage(item.label)}>
              <ListItemIcon>{item.icon}</ListItemIcon>
              <ListItemText primary={item.label} />
            </ListItemButton>
          ))}
        </List>
      </Drawer>
      <Box component="main" sx={{ flexGrow: 1 }}>
        <AppBar position="static" elevation={0} color="inherit">
          <Toolbar>
            <Typography variant="h6" sx={{ flexGrow: 1, fontWeight: 700 }}>{page}</Typography>
            <Chip label="Local / Development" color="success" size="small" />
          </Toolbar>
        </AppBar>
        <Container maxWidth="lg" sx={{ py: 4 }}>
          {page === 'Dashboard' && (
            <Stack spacing={3}>
              <Typography variant="h4" sx={{ fontWeight: 800 }}>Question Matching Operations</Typography>
              <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
                {[
                  ['Jobs', 'Processing'],
                  ['Matching', 'Hybrid ensemble'],
                  ['Governance', 'Immutable decisions'],
                  ['Evaluation', 'Quality metrics'],
                ].map(([title, value]) => (
                  <Card key={title} sx={{ flex: 1 }}>
                    <CardContent>
                      <Typography color="text.secondary">{title}</Typography>
                      <Typography variant="h6">{value}</Typography>
                    </CardContent>
                  </Card>
                ))}
              </Stack>
              <Card>
                <CardContent>
                  <Typography variant="h6" gutterBottom>System status</Typography>
                  <Chip label="API Healthy" color="success" />
                  <Chip label="SQLite Ready" sx={{ ml: 1 }} />
                  <Chip label="Local Matching" sx={{ ml: 1 }} />
                </CardContent>
              </Card>
            </Stack>
          )}

          {page === 'Upload' && (
            <Card>
              <CardContent>
                <Typography variant="h5" gutterBottom>Upload PDF</Typography>
                <Typography color="text.secondary" sx={{ mb: 3 }}>
                  Submit a PDF for question extraction and hybrid matching.
                </Typography>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ alignItems: { sm: 'center' } }}>
                  <Button variant="outlined" component="label">
                    Choose PDF
                    <input hidden type="file" accept=".pdf,application/pdf" onChange={event => setFile(event.target.files?.[0] ?? null)} />
                  </Button>
                  <Typography>{file?.name ?? 'No file selected'}</Typography>
                  <Button variant="contained" disabled={!file || busy} onClick={upload}>Process</Button>
                </Stack>
                {busy && <LinearProgress sx={{ mt: 3 }} />}
                {notice && <Alert sx={{ mt: 3 }} severity={notice.includes('failed') ? 'error' : 'success'}>{notice}</Alert>}
              </CardContent>
            </Card>
          )}

          {page !== 'Dashboard' && page !== 'Upload' && (
            <Card>
              <CardContent>
                <Typography variant="h5" gutterBottom>{page}</Typography>
                <Typography color="text.secondary">
                  Enterprise administration view. API endpoints are available under <code>/swagger</code>.
                </Typography>
                <TextField fullWidth sx={{ mt: 3 }} label="Search" placeholder={`Search ${page.toLowerCase()}`} />
              </CardContent>
            </Card>
          )}
        </Container>
      </Box>
    </Box>
  )
}

export default App
