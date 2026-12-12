import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from './authContext'
import { getLogoutCheck } from '../../Services/Api/Authentication/authApi'

// Atsijungimo patvirtinimo langas: shown when the buyer still has unpaid orders.
function LogoutConfirmModal({ unpaidOrders, isBusy, onConfirm, onCancel }) {
  return (
    <div className="modal-overlay">
      <div className="modal" role="dialog" aria-modal="true" aria-labelledby="logout-title">
        <h2 id="logout-title">Turite neapmokėtų užsakymų</h2>
        <p>
          Neapmokėtų užsakymų: {unpaidOrders}. Juos galėsite apmokėti vėl prisijungę.
          Ar tikrai norite atsijungti?
        </p>
        <div className="modal-actions">
          <button type="button" className="secondary-button" onClick={onCancel} disabled={isBusy}>
            Atšaukti
          </button>
          <button type="button" className="danger-button" onClick={onConfirm} disabled={isBusy}>
            Atsijungti
          </button>
        </div>
      </div>
    </div>
  )
}
function Header() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const [logoutError, setLogoutError] = useState('')
  const [unpaidOrders, setUnpaidOrders] = useState(0)
  const [isBusy, setIsBusy] = useState(false)

  async function FinishLogout() {
    setIsBusy(true)
    try {
      await logout()
      setUnpaidOrders(0)
      navigate('/login', { replace: true })
    } catch (error) {
      setLogoutError(error instanceof Error ? error.message : 'Atsijungti nepavyko.')
    } finally {
      setIsBusy(false)
    }
  }

  async function HandleLogout() {
    setLogoutError('')
    let unpaid = 0
    try {
      unpaid = (await getLogoutCheck())?.unpaidOrders ?? 0
    } catch {
      // If the check fails, logging out is still allowed.
    }

    if (unpaid > 0) {
      // ALT [yra neapmokėtų užsakymų]
      setUnpaidOrders(unpaid)
      return
    }

    // ALT [nėra neapmokėtų užsakymų]
    await FinishLogout()
  }

  function HandleCancel() {
    setUnpaidOrders(0)
    navigate('/')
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
        {/* Pagrindinis langas -> Užsakymų valdyklis (perėjimas į užsakymų sąrašą) */}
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
            <button type="button" className="register-button" onClick={HandleLogout} disabled={isBusy}>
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

      {unpaidOrders > 0 && (
        <LogoutConfirmModal
          unpaidOrders={unpaidOrders}
          isBusy={isBusy}
          onConfirm={FinishLogout}
          onCancel={HandleCancel}
        />
      )}
    </header>
  )
}

export default Header
