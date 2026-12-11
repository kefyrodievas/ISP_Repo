import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from './authContext'

function RequireAuth({ children, role }) {
  const { user, isLoading, error } = useAuth()
  const location = useLocation()

  if (isLoading) {
    return <p role="status">Tikrinama paskyra...</p>
  }

  if (error && !user) {
    return (
      <section className="register-page">
        <p role="alert" className="catalog-error">{error}</p>
      </section>
    )
  }

  if (!user) {
    return <Navigate to="/login" state={{ from: location }} replace />
  }

  if (role && user.role !== role) {
    return <Navigate to="/" replace />
  }

  return children
}

export function ProtectedPage({ children, role }) {
  return (
    <RequireAuth role={role}>
      {children}
    </RequireAuth>
  )
}
