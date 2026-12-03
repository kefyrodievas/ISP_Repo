import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'
import FormField from '../../components/forms/FormField'

function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [errorMessage, setErrorMessage] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  async function HandleSubmit(event) {
    event.preventDefault()
    setErrorMessage('')
    setIsSubmitting(true)
    const formData = new FormData(event.currentTarget)

    try {
      await login({
        identifier: formData.get('identifier'),
        password: formData.get('password'),
      })
      navigate(location.state?.from?.pathname || '/', { replace: true })
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Prisijungti nepavyko.')
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <section className="register-page">
      <form className="register-form" onSubmit={HandleSubmit}>
        <h1>Prisijungimas</h1>

        <p className="register-description">
          Prisijunk prie savo PCBuilder paskyros.
        </p>

        {errorMessage && <p role="alert" className="catalog-error">{errorMessage}</p>}

        <FormField
          id="identifier"
          label="El. paštas arba slapyvardis"
          placeholder="Įveskite el. paštą arba slapyvardį"
          autoComplete="username"
        />

        <FormField
          id="password"
          label="Slaptažodis"
          type="password"
          placeholder="Įveskite slaptažodį"
          autoComplete="current-password"
        />

        <button type="submit" className="register-submit" disabled={isSubmitting}>
          {isSubmitting ? 'Jungiama...' : 'Prisijungti'}
        </button>

        <p className="register-login">
          Dar neturite paskyros? <Link to="/register">Registruokitės</Link>
        </p>
      </form>
    </section>
  )
}

export default LoginPage