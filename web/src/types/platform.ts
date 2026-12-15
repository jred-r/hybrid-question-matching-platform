export type Page = 'Overview' | 'Upload' | 'Repository' | 'Review Queue' | 'Evaluations'
export type ApiStatus = 'Checking' | 'Healthy' | 'Unavailable'
export type Notice = { message: string; severity: 'success' | 'error' | 'info' } | null

export interface Analytics {
  jobs: number
  matches: number
  review: number
  averageConfidenceScore: number
}

export interface Question {
  id: string
  text: string
  category?: string | null
}

export interface QuestionList {
  items: Question[]
  total: number
}

export interface ReviewItem {
  id: string
  matchResultId: string
  status: string
  createdAt: string
}

export interface UploadResponse {
  id: string
  status: string
  correlationId: string
  extractedQuestionCount: number
}
