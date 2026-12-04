
import { useEffect, useMemo, useState } from 'react'
import * as authApi from '../data/authApi'
import { AuthContext } from './authContext'

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let isActive = true

    authApi.getCurrentUser()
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
      const currentUser = await authApi.login(credentials)
      setError('')
      setUser(currentUser)
      return currentUser
    },
    async register(account) {
      const currentUser = await authApi.register(account)
      setError('')
      setUser(currentUser)
      return currentUser
    },
    async updateProfile(profile) {
      const currentUser = await authApi.updateProfile(profile)
      setUser(currentUser)
      return currentUser
    },
    changePassword(passwords) {
      return authApi.changePassword(passwords)
    },
    async logout() {
      await authApi.logout()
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
