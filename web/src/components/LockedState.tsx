import { Box, Button, Typography } from '@mui/material'
import LockOutlinedIcon from '@mui/icons-material/LockOutlined'

export function LockedState({ onSignIn }: { onSignIn: () => void }) {
  return (
    <Box className="locked-state">
      <Box className="locked-icon"><LockOutlinedIcon /></Box>
      <Typography className="locked-title">Administrator sign-in required</Typography>
      <Typography className="locked-detail">Sign in with an authorized account to view and resolve pending review items.</Typography>
      <Button variant="contained" className="primary-action" onClick={onSignIn}>Sign in</Button>
    </Box>
  )
}
