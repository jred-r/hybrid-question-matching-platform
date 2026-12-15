import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { ThemeProvider, createTheme } from '@mui/material/styles'
import { PublicClientApplication } from '@azure/msal-browser'
import { MsalProvider } from '@azure/msal-react'
import { msalConfig } from './authConfig'
import './index.css'
import App from './App.tsx'

const theme = createTheme({
  palette: { primary: { main: '#2563eb' }, background: { default: '#f8fafc' } },
  typography: { fontFamily: 'Inter, "Segoe UI", Arial, sans-serif' },
})
const msalInstance = new PublicClientApplication(msalConfig)

const start = async () => {
  await msalInstance.initialize()
  createRoot(document.getElementById('root')!).render(
    <StrictMode>
      <ThemeProvider theme={theme}>
        <MsalProvider instance={msalInstance}>
          <App />
        </MsalProvider>
      </ThemeProvider>
    </StrictMode>,
  )
}

void start()
