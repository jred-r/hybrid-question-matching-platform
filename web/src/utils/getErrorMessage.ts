import axios from 'axios'

export function getErrorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    const body = error.response?.data
    if (typeof body === 'string') return body
    return body?.detail ?? body?.title ?? error.message
  }
  return error instanceof Error ? error.message : 'Something went wrong.'
}
