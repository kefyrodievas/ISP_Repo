import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'
import FormField from '../../components/forms/FormField'
import AddressFields from '../../components/forms/AddressFields'
import { readAddress } from '../../components/forms/addressForm'

function RegisterPage() {
  const { register } = useAuth()
  const navigate = useNavigate()
  const [errorMessage, setErrorMessage] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [withAddress, setWithAddress] = useState(false)

  async function HandleSubmit(event) {
    event.preventDefault()
    setErrorMessage('')
    const formData = new FormData(event.currentTarget)
    const password = formData.get('password')

    if (password !== formData.get('confirmPassword')) {
      setErrorMessage('Slaptažodžiai nesutampa.')
      return
    }

    setIsSubmitting(true)
    try {
      await register({
        username: formData.get('username'),
        firstName: formData.get('firstName'),
        lastName: formData.get('lastName'),
        email: formData.get('email'),
        password,
        role: formData.get('role'),
        address: withAddress ? readAddress(formData) : null,
      })
      // ALT [duomenys teisingi ir el. paštas laisvas]: success message in the login window.
      navigate('/login', { replace: true, state: { registered: true } })
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Registracija nepavyko.')
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <section className="register-page">
      <form className="register-form" onSubmit={HandleSubmit}>
        <h1>Registracija</h1>

        <p className="register-description">
          Sukurk paskyrą ir naudokis visomis PCBuilder galimybėmis.
        </p>

        {errorMessage && <p role="alert" className="catalog-error">{errorMessage}</p>}

        <FormField
          id="username"
          label="Slapyvardis"
          placeholder="Įveskite slapyvardį"
          autoComplete="username"
          minLength={3}
        />

        <FormField
          id="firstName"
          label="Vardas"
          placeholder="Įveskite vardą"
          autoComplete="given-name"
        />

        <FormField
          id="lastName"
          label="Pavardė"
          placeholder="Įveskite pavardę"
          autoComplete="family-name"
        />

        <FormField
          id="email"
          label="El. paštas"
          type="email"
          placeholder="vardas@example.com"
          autoComplete="email"
        />

        <label htmlFor="role">Rolė</label>
        <select id="role" name="role" required defaultValue="">
          <option value="" disabled>Pasirinkite rolę</option>
          <option value="Pirkėjas">Pirkėjas</option>
          <option value="Pardavėjas">Pardavėjas</option>
        </select>

        <FormField
          id="password"
          label="Slaptažodis"
          type="password"
          placeholder="Įveskite slaptažodį"
          autoComplete="new-password"
          minLength={8}
        />

        <FormField
          id="confirmPassword"
          label="Pakartokite slaptažodį"
          type="password"
          placeholder="Pakartokite slaptažodį"
          autoComplete="new-password"
          minLength={8}
        />

        {/* OPT [svečias nori nurodyti adresą] */}
        <label className="form-checkbox">
          <input
            type="checkbox"
            checked={withAddress}
            onChange={(event) => setWithAddress(event.target.checked)}
          />
          Nurodyti adresą (nebūtina)
        </label>

        {withAddress && <AddressFields />}

        <button type="submit" className="register-submit" disabled={isSubmitting}>
          {isSubmitting ? 'Registruojama...' : 'Registruotis'}
        </button>

        <p className="register-login">
          Jau turite paskyrą? <Link to="/login">Prisijunkite</Link>
        </p>
      </form>
    </section>
  )
}

export default RegisterPage
