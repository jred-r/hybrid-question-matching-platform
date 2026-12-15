import type { ReactNode } from 'react'
import {
  Box, Divider, Drawer, List, ListItemButton, ListItemIcon, ListItemText, Typography,
} from '@mui/material'
import CloudUploadOutlinedIcon from '@mui/icons-material/CloudUploadOutlined'
import DashboardOutlinedIcon from '@mui/icons-material/DashboardOutlined'
import FactCheckOutlinedIcon from '@mui/icons-material/FactCheckOutlined'
import ScienceOutlinedIcon from '@mui/icons-material/ScienceOutlined'
import StorageOutlinedIcon from '@mui/icons-material/StorageOutlined'
import type { ApiStatus, Page } from '../types/platform'

const drawerWidth = 236

const navigation: { label: Page; icon: ReactNode }[] = [
  { label: 'Overview', icon: <DashboardOutlinedIcon /> },
  { label: 'Upload', icon: <CloudUploadOutlinedIcon /> },
  { label: 'Repository', icon: <StorageOutlinedIcon /> },
  { label: 'Review Queue', icon: <FactCheckOutlinedIcon /> },
  { label: 'Evaluations', icon: <ScienceOutlinedIcon /> },
]

interface SidebarProps {
  apiStatus: ApiStatus
  mobileOpen: boolean
  onMobileClose: () => void
  onNavigate: (page: Page) => void
  page: Page
  reviewCount: number
}

export function Sidebar({
  apiStatus, mobileOpen, onMobileClose, onNavigate, page, reviewCount,
}: SidebarProps) {
  const content = (
    <Box className="sidebar-content">
      <Box className="brand-lockup">
        <Box className="brand-mark">HQ</Box>
        <Typography className="brand-name">HQMP</Typography>
      </Box>
      <Divider className="sidebar-divider" />
      <List disablePadding className="nav-list">
        {navigation.map(item => (
          <ListItemButton
            key={item.label}
            className={`nav-item${page === item.label ? ' nav-item-active' : ''}`}
            selected={page === item.label}
            onClick={() => onNavigate(item.label)}
          >
            <ListItemIcon>{item.icon}</ListItemIcon>
            <ListItemText primary={item.label} />
            {item.label === 'Review Queue' && reviewCount > 0 ? (
              <Box className="nav-count">{reviewCount}</Box>
            ) : null}
          </ListItemButton>
        ))}
      </List>
      <Box className="sidebar-bottom">
        <Box className="sidebar-status">
          <Box className={`status-dot status-${apiStatus.toLowerCase()}`} />
          <Typography className="sidebar-status-title">API: {apiStatus}</Typography>
        </Box>
      </Box>
    </Box>
  )

  return (
    <>
      <Drawer
        variant="permanent"
        className="desktop-drawer"
        sx={{ width: drawerWidth, flexShrink: 0, '& .MuiDrawer-paper': { width: drawerWidth } }}
      >
        {content}
      </Drawer>
      <Drawer
        variant="temporary"
        open={mobileOpen}
        onClose={onMobileClose}
        className="mobile-drawer"
        ModalProps={{ keepMounted: true }}
        sx={{ '& .MuiDrawer-paper': { width: drawerWidth } }}
      >
        {content}
      </Drawer>
    </>
  )
}
