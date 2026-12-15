import { useEffect, useState } from 'react'
import { platformApi } from '../services/platformApi'
import type { Analytics, ApiStatus, Question } from '../types/platform'

export function useDashboardData() {
  const [apiStatus, setApiStatus] = useState<ApiStatus>('Checking')
  const [analytics, setAnalytics] = useState<Analytics | null>(null)
  const [questions, setQuestions] = useState<Question[]>([])
  const [questionTotal, setQuestionTotal] = useState(0)

  useEffect(() => {
    let active = true
    void platformApi.checkHealth()
      .then(() => { if (active) setApiStatus('Healthy') })
      .catch(() => { if (active) setApiStatus('Unavailable') })
    void platformApi.getAnalytics()
      .then(data => { if (active) setAnalytics(data) })
      .catch(() => { if (active) setAnalytics(null) })
    void platformApi.getQuestions()
      .then(data => {
        if (!active) return
        setQuestions(data.items)
        setQuestionTotal(data.total)
      })
      .catch(() => { if (active) setQuestions([]) })
    return () => { active = false }
  }, [])

  return { analytics, apiStatus, questions, questionTotal }
}
