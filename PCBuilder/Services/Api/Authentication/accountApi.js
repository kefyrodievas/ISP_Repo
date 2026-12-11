import { useEffect, useState } from 'react'
import { getProfile } from './authApi'

// Loads the signed-in user's profile for the profile pages.
export function useProfile() {
  const [state, setState] = useState({ profile: null, error: '' })

  useEffect(() => {
    const controller = new AbortController()

    getProfile(controller.signal)
      .then((profile) => setState({ profile, error: '' }))
      .catch((error) => {
        if (!controller.signal.aborted) {
          setState({ profile: null, error: error.message })
        }
      })

    return () => controller.abort()
  }, [])

  return state
}
