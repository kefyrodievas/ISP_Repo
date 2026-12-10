import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'
import FormField from '../../components/forms/FormField'
import AddressFields from '../../components/forms/AddressFields'
import { readAddress } from '../../components/forms/addressForm'
import { useProfile } from './useProfile'

function ProfileForm({ profile }) {
  const { updateProfile } = useAuth()
  const navigate = useNavigate()
  const [errorMessage, setErrorMessage] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [withAddress, setWithAddress] = useState(Boolean(profile.address))

  async function HandleSubmit(event) {
    event.preventDefault()
    setErrorMessage('')
    setIsSubmitting(true)
    const formData = new FormData(event.currentTarget)

    try {
      await updateProfile({
        username: formData.get('username'),
        firstName: formData.get('firstName'),
        lastName: formData.get('lastName'),
        email: formData.get('email'),
        address: withAddress ? readAddress(formData) : null,
      })
      // ALT [formatai teisingi]: back to the profile view window.
      navigate('/profile', { state: { saved: true } })
    } catch (error) {
      // ALT [formatai neteisingi]: the error stays in the edit window.
      setErrorMessage(error instanceof Error ? error.message : 'Profilio išsaugoti nepavyko.')
      setIsSubmitting(false)
    }
  }

  return (
    <form className="register-form" onSubmit={HandleSubmit}>
      <h1>Profilio redagavimas</h1>

      <p className="register-description">
        Rolė: {profile.role}
      </p>

      {errorMessage && <p role="alert" className="catalog-error">{errorMessage}</p>}

      <FormField
        id="username"
        label="Slapyvardis"
        autoComplete="username"
        minLength={3}
        defaultValue={profile.username}
      />

      <FormField
        id="firstName"
        label="Vardas"
        autoComplete="given-name"
        defaultValue={profile.firstName}
      />

      <FormField
        id="lastName"
        label="Pavardė"
        autoComplete="family-name"
        defaultValue={profile.lastName}
      />

      <FormField
        id="email"
        label="El. paštas"
        type="email"
        autoComplete="email"
        defaultValue={profile.email}
      />

      <label className="form-checkbox">
        <input
          type="checkbox"
          checked={withAddress}
          onChange={(event) => setWithAddress(event.target.checked)}
        />
        Nurodyti adresą
      </label>

      {withAddress && <AddressFields address={profile.address} />}

      <div className="form-actions">
        <Link to="/profile" className="secondary-button">Atšaukti</Link>
        <button type="submit" className="register-submit" disabled={isSubmitting}>
          {isSubmitting ? 'Saugoma...' : 'Išsaugoti'}
        </button>
      </div>
    </form>
  )
}

function PasswordForm() {
  const { changePassword } = useAuth()
  const [errorMessage, setErrorMessage] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  async function HandleSubmit(event) {
    event.preventDefault()
    setErrorMessage('')
    setSuccessMessage('')
    const form = event.currentTarget
    const formData = new FormData(form)
    const newPassword = formData.get('newPassword')

    if (newPassword !== formData.get('confirmNewPassword')) {
      setErrorMessage('Slaptažodžiai nesutampa.')
      return
    }

    setIsSubmitting(true)
    try {
      await changePassword({
        currentPassword: formData.get('currentPassword'),
        newPassword,
      })
      form.reset()
      setSuccessMessage('Slaptažodis pakeistas.')
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Slaptažodžio pakeisti nepavyko.')
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <form className="register-form" onSubmit={HandleSubmit}>
      <h1>Slaptažodis</h1>

      <p className="register-description">
        Norėdami pakeisti slaptažodį, įveskite dabartinį.
      </p>

      {errorMessage && <p role="alert" className="catalog-error">{errorMessage}</p>}
      {successMessage && <p role="status" className="admin-success-banner">{successMessage}</p>}

      <FormField
        id="currentPassword"
        label="Dabartinis slaptažodis"
        type="password"
        autoComplete="current-password"
      />

      <FormField
        id="newPassword"
        label="Naujas slaptažodis"
        type="password"
        placeholder="Bent 8 simboliai"
        autoComplete="new-password"
        minLength={8}
      />

      <FormField
        id="confirmNewPassword"
        label="Pakartokite naują slaptažodį"
        type="password"
        autoComplete="new-password"
        minLength={8}
      />

      <button type="submit" className="register-submit" disabled={isSubmitting}>
        {isSubmitting ? 'Keičiama...' : 'Pakeisti slaptažodį'}
      </button>
    </form>
  )
}

// Profilio redagavimo langas
function ProfileEditPage() {
  const { profile, error } = useProfile()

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
    <section className="register-page profile-page">
      <ProfileForm profile={profile} />
      <PasswordForm />
    </section>
  )
}

export default ProfileEditPage
