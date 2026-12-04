import { useState } from 'react'
import { useAuth } from '../../auth/useAuth'
import FormField from '../../components/forms/FormField'

function ProfileForm() {
  const { user, updateProfile } = useAuth()
  const [errorMessage, setErrorMessage] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  async function HandleSubmit(event) {
    event.preventDefault()
    setErrorMessage('')
    setSuccessMessage('')
    setIsSubmitting(true)
    const formData = new FormData(event.currentTarget)

    try {
      await updateProfile({
        username: formData.get('username'),
        firstName: formData.get('firstName'),
        lastName: formData.get('lastName'),
        email: formData.get('email'),
      })
      setSuccessMessage('Profilis išsaugotas.')
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Profilio išsaugoti nepavyko.')
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <form className="register-form" onSubmit={HandleSubmit}>
      <h1>Mano profilis</h1>

      <p className="register-description">
        Rolė: {user.role}
      </p>

      {errorMessage && <p role="alert" className="catalog-error">{errorMessage}</p>}
      {successMessage && <p role="status" className="admin-success-banner">{successMessage}</p>}

      <FormField
        id="username"
        label="Slapyvardis"
        autoComplete="username"
        minLength={3}
        defaultValue={user.username}
      />

      <FormField
        id="firstName"
        label="Vardas"
        autoComplete="given-name"
        defaultValue={user.firstName}
      />

      <FormField
        id="lastName"
        label="Pavardė"
        autoComplete="family-name"
        defaultValue={user.lastName}
      />

      <FormField
        id="email"
        label="El. paštas"
        type="email"
        autoComplete="email"
        defaultValue={user.email}
      />

      <button type="submit" className="register-submit" disabled={isSubmitting}>
        {isSubmitting ? 'Saugoma...' : 'Išsaugoti'}
      </button>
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

function ProfilePage() {
  return (
    <section className="register-page profile-page">
      <ProfileForm />
      <PasswordForm />
    </section>
  )
}

export default ProfilePage
