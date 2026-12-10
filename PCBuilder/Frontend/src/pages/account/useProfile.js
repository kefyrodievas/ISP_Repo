import { useEffect, useState } from 'react'
import * as authApi from '../../data/authApi'

// Loads the signed-in user's profile (with address) for the profile pages.
export function useProfile() {
  const [state, setState] = useState({ profile: null, error: '' })

  useEffect(() => {
    const controller = new AbortController()

    authApi.getProfile(controller.signal)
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
