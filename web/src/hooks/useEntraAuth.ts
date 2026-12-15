import { useCallback } from 'react'
import { InteractionRequiredAuthError } from '@azure/msal-browser'
import { useIsAuthenticated, useMsal } from '@azure/msal-react'
import { loginRequest } from '../authConfig'

export function useEntraAuth() {
  const { instance, accounts } = useMsal()
  const isAuthenticated = useIsAuthenticated()
  const account = instance.getActiveAccount() ?? accounts[0]

  const signIn = useCallback(async () => {
    const response = await instance.loginPopup(loginRequest)
    instance.setActiveAccount(response.account)
  }, [instance])

  const signOut = useCallback(async () => {
    await instance.logoutPopup({ account })
  }, [account, instance])

  const getAccessToken = useCallback(async () => {
    if (!account) throw new Error('Sign in before using admin features.')
    try {
      const response = await instance.acquireTokenSilent({ ...loginRequest, account })
      return response.accessToken
    } catch (error) {
      if (!(error instanceof InteractionRequiredAuthError)) throw error
      const response = await instance.acquireTokenPopup({ ...loginRequest, account })
      return response.accessToken
    }
  }, [account, instance])

  return {
    accountName: account?.name ?? 'Account',
    getAccessToken,
    isAuthenticated,
    signIn,
    signOut,
  }
}
