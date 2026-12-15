import { Avatar, Box, Button, IconButton, Toolbar, Typography } from '@mui/material'
import LoginOutlinedIcon from '@mui/icons-material/LoginOutlined'
import MenuRoundedIcon from '@mui/icons-material/MenuRounded'
import type { Page } from '../types/platform'

interface TopBarProps {
  accountName: string
  isAuthenticated: boolean
  onMenu: () => void
  onSignIn: () => void
  onSignOut: () => void
  page: Page
}

export function TopBar({
  accountName, isAuthenticated, onMenu, onSignIn, onSignOut, page,
}: TopBarProps) {
  return (
    <Box className="topbar">
      <Toolbar className="topbar-inner">
        <IconButton className="mobile-menu" onClick={onMenu} aria-label="Open navigation">
          <MenuRoundedIcon />
        </IconButton>
        <Typography className="topbar-page">{page}</Typography>
        <Box className="topbar-actions">
          {isAuthenticated ? (
            <Button
              className="account-button"
              onClick={onSignOut}
              startIcon={<Avatar className="account-avatar">{accountName.slice(0, 1).toUpperCase()}</Avatar>}
            >
              {accountName} · Sign out
            </Button>
          ) : (
            <Button className="account-button" onClick={onSignIn} startIcon={<LoginOutlinedIcon />}>
              Sign in
            </Button>
          )}
        </Box>
      </Toolbar>
    </Box>
  )
}
