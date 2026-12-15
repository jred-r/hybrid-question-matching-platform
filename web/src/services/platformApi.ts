import axios from 'axios'
import type { Analytics, QuestionList, ReviewItem, UploadResponse } from '../types/platform'

const apiBase = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/+$/, '')
const client = axios.create({ baseURL: `${apiBase}/api/v1` })

export const platformApi = {
  async checkHealth(): Promise<void> {
    await client.get('/health')
  },

  async getAnalytics(): Promise<Analytics> {
    const response = await client.get<Analytics>('/analytics')
    return response.data
  },

  async getQuestions(pageSize = 100): Promise<QuestionList> {
    const response = await client.get<QuestionList>(`/questions?pageSize=${pageSize}`)
    return response.data
  },

  async uploadDocument(file: File, accessToken: string): Promise<UploadResponse> {
    const form = new FormData()
    form.append('file', file)
    const response = await client.post<UploadResponse>('/jobs', form, {
      headers: { Authorization: `Bearer ${accessToken}` },
    })
    return response.data
  },

  async getReviewQueue(accessToken: string): Promise<ReviewItem[]> {
    const response = await client.get<ReviewItem[]>('/review', {
      headers: { Authorization: `Bearer ${accessToken}` },
    })
    return response.data
  },

  async decideReview(id: string, status: 'Approved' | 'Rejected', accessToken: string): Promise<void> {
    await client.post(`/review/${id}`, { status }, {
      headers: { Authorization: `Bearer ${accessToken}` },
    })
  },
}
