import { useCallback, useState } from 'react'
import { platformApi } from '../services/platformApi'
import type { ReviewItem } from '../types/platform'
import { getErrorMessage } from '../utils/getErrorMessage'

export function useReviewQueue(getAccessToken: () => Promise<string>) {
  const [items, setItems] = useState<ReviewItem[]>([])
  const [isLoading, setIsLoading] = useState(false)
  const [error, setError] = useState('')

  const refresh = useCallback(async () => {
    setIsLoading(true)
    setError('')
    try {
      const accessToken = await getAccessToken()
      setItems(await platformApi.getReviewQueue(accessToken))
    } catch (loadError) {
      setError(getErrorMessage(loadError))
    } finally {
      setIsLoading(false)
    }
  }, [getAccessToken])

  const decide = useCallback(async (id: string, status: 'Approved' | 'Rejected') => {
    const accessToken = await getAccessToken()
    await platformApi.decideReview(id, status, accessToken)
    setItems(current => current.filter(item => item.id !== id))
  }, [getAccessToken])

  return { decide, error, isLoading, items, refresh }
}
