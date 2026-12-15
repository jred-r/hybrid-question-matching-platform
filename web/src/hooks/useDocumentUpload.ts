import { useCallback, useState } from 'react'
import { platformApi } from '../services/platformApi'
import type { UploadResponse } from '../types/platform'

export function useDocumentUpload(getAccessToken: () => Promise<string>) {
  const [file, setFile] = useState<File | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  const submit = useCallback(async (): Promise<UploadResponse> => {
    if (!file) throw new Error('Choose a PDF before submitting.')
    setIsSubmitting(true)
    try {
      const accessToken = await getAccessToken()
      const result = await platformApi.uploadDocument(file, accessToken)
      setFile(null)
      return result
    } finally {
      setIsSubmitting(false)
    }
  }, [file, getAccessToken])

  return { file, isSubmitting, setFile, submit }
}
