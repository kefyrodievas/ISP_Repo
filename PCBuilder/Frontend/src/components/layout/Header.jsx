import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'

function Header() {
  const { user, logout } = useAuth()
  const [logoutError, setLogoutError] = useState('')

  async function HandleLogout() {
    setLogoutError('')
    try {
      await logout()
    } catch (error) {
      setLogoutError(error instanceof Error ? error.message : 'Atsijungti nepavyko.')
    }
  }

  return (
    <header className="navbar">
      <Link className="logo" to="/">
        PC<span>Builder</span>
      </Link>

      <nav className="nav-links">
        <Link to="/">Pagrindinis</Link>
        <Link to="/catalog">Komponentai</Link>
        <Link to="/configurations">Komplektacijos</Link>
        {user?.role === 'Pirkėjas' && <Link to="/orders">Mano užsakymai</Link>}
        {user?.role === 'Administratorius' && (
          <Link to="/admin/accounts">Administravimas</Link>
        )}
        {user?.role === 'Pardavėjas' && (
          <>
            <Link to="/components">Komponentų valdymas</Link>
            <Link to="/sales">Pardavimų ataskaita</Link>
          </>
        )}
      </nav>

      <div className="nav-actions">
        {user?.role === 'Pirkėjas' && (
          <Link className="cart-nav-link" to="/cart" aria-label="Atidaryti krepšelį" title="Krepšelis">
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
              <circle cx="9" cy="21" r="1" />
              <circle cx="20" cy="21" r="1" />
              <path d="M1 2h2l2.4 12.4a2 2 0 0 0 2 1.6h11.5a2 2 0 0 0 2-1.6L23 6H4" />
            </svg>
            <span>Krepšelis</span>
          </Link>
        )}
        {user ? (
          <>
            <Link className="login-button" to="/profile" title="Mano profilis">
              {user.username}
            </Link>
            <button type="button" className="register-button" onClick={HandleLogout}>
              Atsijungti
            </button>
          </>
        ) : (
          <>
            <Link className="login-button" to="/login">Prisijungti</Link>
            <Link className="register-button" to="/register">Registruotis</Link>
          </>
        )}
        {logoutError && <span role="alert">{logoutError}</span>}
      </div>
    </header>
  )
}

export default Header
