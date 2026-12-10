import { Link, useLocation } from 'react-router-dom'
import { formatDate } from '../../api/format'
import { useProfile } from './useProfile'

function formatAddress(address) {
  const house = [address.houseNumber, address.apartmentNumber].filter(Boolean).join('-')
  return [`${address.street}${house ? ` ${house}` : ''}`, address.city, address.postalCode, address.country]
    .join(', ')
}

// Profilio peržiūros langas
function ProfilePage() {
  const location = useLocation()
  const { profile, error } = useProfile()
  const justSaved = Boolean(location.state?.saved)

  if (error) {
    return (
      <section className="register-page">
        <p role="alert" className="catalog-error">{error}</p>
      </section>
    )
  }

  if (!profile) {
    return (
      <section className="register-page">
        <p role="status">Kraunama...</p>
      </section>
    )
  }

  return (
    <section className="register-page">
      <div className="register-form">
        <h1>Mano profilis</h1>

        <p className="register-description">
          Jūsų paskyros duomenys.
        </p>

        {justSaved && (
          <p role="status" className="admin-success-banner">Profilis išsaugotas.</p>
        )}

        <dl className="profile-details">
          <dt>Slapyvardis</dt>
          <dd>{profile.username}</dd>
          <dt>Vardas, pavardė</dt>
          <dd>{profile.firstName} {profile.lastName}</dd>
          <dt>El. paštas</dt>
          <dd>{profile.email}</dd>
          <dt>Rolė</dt>
          <dd>{profile.role}</dd>
          <dt>Registracijos data</dt>
          <dd>{formatDate(profile.registeredAt)}</dd>
          <dt>Adresas</dt>
          <dd>{profile.address ? formatAddress(profile.address) : 'Nenurodytas'}</dd>
        </dl>

        <Link to="/profile/edit" className="register-submit profile-edit-link">
          Redaguoti profilį
        </Link>
      </div>
    </section>
  )
}

export default ProfilePage
