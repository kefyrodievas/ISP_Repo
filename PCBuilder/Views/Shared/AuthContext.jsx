import { useEffect, useMemo, useState } from 'react'
import {
  changePassword as changeAccountPassword,
  getCurrentUser,
  login as loginAccount,
  logout as logoutAccount,
  register as registerAccount,
  updateProfile as updateAccountProfile,
} from '../../Services/Api/Authentication/authApi'
import { AuthContext } from './authContext'

export { AuthContext, useAuth } from './authContext'

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let isActive = true

    getCurrentUser()
      .then((currentUser) => {
        if (isActive) {
          setUser(currentUser)
          setError('')
        }
      })
      .catch((requestError) => {
        if (!isActive) return

        if (requestError.status !== 401) {
          setError(requestError.message)
        }
      })
      .finally(() => {
        if (isActive) {
          setIsLoading(false)
        }
      })

    return () => {
      isActive = false
    }
  }, [])

  const value = useMemo(() => ({
    user,
    isLoading,
    error,
    async login(credentials) {
      const currentUser = await loginAccount(credentials)
      setError('')
      setUser(currentUser)
      return currentUser
    },
    async register(account) {
      const currentUser = await registerAccount(account)
      setError('')
      return currentUser
    },
    async updateProfile(profile) {
      const currentUser = await updateAccountProfile(profile)
      setError('')
      setUser(currentUser)
      return currentUser
    },
    changePassword(passwords) {
      return changeAccountPassword(passwords)
    },
    async logout() {
      await logoutAccount()
      setUser(null)
      setError('')
    },
  }), [error, isLoading, user])

  return (
    <AuthContext.Provider value={value}>
      {isLoading
        ? <p role="status">Tikrinama paskyra...</p>
        : children}
    </AuthContext.Provider>
  )
}
