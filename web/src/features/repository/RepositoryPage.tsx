import { useMemo, useState } from 'react'
import {
  Box, Card, CardContent, InputAdornment, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography,
} from '@mui/material'
import SearchRoundedIcon from '@mui/icons-material/SearchRounded'
import StorageOutlinedIcon from '@mui/icons-material/StorageOutlined'
import type { Question } from '../../types/platform'

export function RepositoryPage({ questions }: { questions: Question[] }) {
  const [query, setQuery] = useState('')
  const filteredQuestions = useMemo(() => {
    const search = query.trim().toLowerCase()
    if (!search) return questions
    return questions.filter(question =>
      `${question.text} ${question.category ?? ''}`.toLowerCase().includes(search),
    )
  }, [query, questions])

  return (
    <Card className="surface-card repository-page">
      <CardContent className="panel-content">
        <Box className="panel-heading repository-page-heading">
          <Box>
            <Typography className="panel-title">Questions</Typography>
            <Typography className="panel-meta">
              Showing {filteredQuestions.length} of {questions.length}
            </Typography>
          </Box>
          <TextField
            size="small"
            value={query}
            onChange={event => setQuery(event.target.value)}
            placeholder="Filter by question or category…"
            className="repository-search"
            slotProps={{
              input: {
                startAdornment: (
                  <InputAdornment position="start">
                    <SearchRoundedIcon fontSize="small" />
                  </InputAdornment>
                ),
              },
            }}
          />
        </Box>

        {filteredQuestions.length === 0 ? (
          <Box className="empty-state">
            <StorageOutlinedIcon />
            <Typography>{questions.length === 0 ? 'No repository questions available.' : 'No questions match your filter.'}</Typography>
          </Box>
        ) : (
          <Table size="small" className="enterprise-table">
            <TableHead>
              <TableRow>
                <TableCell>Question</TableCell>
                <TableCell width={200}>Category</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {filteredQuestions.map(question => (
                <TableRow key={question.id} hover>
                  <TableCell className="table-primary-cell">{question.text}</TableCell>
                  <TableCell className="table-secondary-cell">{question.category ?? 'Uncategorized'}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
      </CardContent>
    </Card>
  )
}
