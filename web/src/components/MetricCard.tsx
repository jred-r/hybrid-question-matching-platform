import type { ReactNode } from 'react'
import { Box, Card, CardContent, Typography } from '@mui/material'

interface MetricCardProps {
  color: 'blue' | 'violet' | 'amber' | 'green'
  icon: ReactNode
  label: string
  value: string
}

export function MetricCard({ color, icon, label, value }: MetricCardProps) {
  return (
    <Card className={`metric-card metric-${color}`}>
      <CardContent className="metric-content">
        <Box className="metric-top">
          <Typography className="metric-label">{label}</Typography>
          <Box className="metric-icon">{icon}</Box>
        </Box>
        <Typography className="metric-value">{value}</Typography>
      </CardContent>
    </Card>
  )
}
