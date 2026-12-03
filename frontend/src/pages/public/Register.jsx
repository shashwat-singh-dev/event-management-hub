import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import Alert from '../../components/ui/Alert'
import Button from '../../components/ui/Button'
import { TextField } from '../../components/ui/FormFields'
import { useAuth } from '../../context/useAuth'
import { getErrorMessage, getFieldErrors } from '../../services/apiClient'
import { homePathFor } from '../../utils/roles'

const PASSWORD_HINT = 'At least 8 characters, with an uppercase letter, a lowercase letter and a number.'

function validate(form) {
  const errors = {}
  if (form.fullName.trim().length < 2) errors.fullName = 'Enter your full name.'
  if (!/^\S+@\S+\.\S+$/.test(form.email.trim())) errors.email = 'Enter a valid email address.'
  if (form.password.length < 8) errors.password = PASSWORD_HINT
  else if (!/[a-z]/.test(form.password) || !/[A-Z]/.test(form.password) || !/\d/.test(form.password)) {
    errors.password = PASSWORD_HINT
  }
  if (form.confirm !== form.password) errors.confirm = 'The passwords do not match.'
  return errors
}

export default function Register() {
  const { register } = useAuth()
  const navigate = useNavigate()

  const [form, setForm] = useState({ fullName: '', email: '', password: '', confirm: '' })
  const [fieldErrors, setFieldErrors] = useState({})
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  const update = (field) => (event) => setForm((current) => ({ ...current, [field]: event.target.value }))

  const onSubmit = async (event) => {
    event.preventDefault()
    setError('')

    const problems = validate(form)
    setFieldErrors(problems)
    if (Object.keys(problems).length > 0) return

    setSubmitting(true)
    try {
      const user = await register(form.fullName.trim(), form.email.trim(), form.password)
      navigate(homePathFor(user.roles), { replace: true })
    } catch (err) {
      const serverFields = getFieldErrors(err)
      setFieldErrors(serverFields)
      setError(Object.keys(serverFields).length ? '' : getErrorMessage(err, 'Could not create the account. Please try again.'))
      setSubmitting(false)
    }
  }

  return (
    <div className="auth-page">
      <div className="card auth-card">
        <h1>Create your account</h1>
        <p className="muted">Register to discover events and book your seat.</p>

        {error && <Alert tone="error">{error}</Alert>}

        <form onSubmit={onSubmit} noValidate>
          <TextField label="Full name" autoComplete="name" value={form.fullName} onChange={update('fullName')} error={fieldErrors.fullName} />
          <TextField label="Email" type="email" autoComplete="email" value={form.email} onChange={update('email')} error={fieldErrors.email} />
          <TextField label="Password" type="password" autoComplete="new-password" value={form.password} onChange={update('password')} error={fieldErrors.password} hint={PASSWORD_HINT} />
          <TextField label="Confirm password" type="password" autoComplete="new-password" value={form.confirm} onChange={update('confirm')} error={fieldErrors.confirm} />
          <Button type="submit" loading={submitting} className="btn-block">
            Create account
          </Button>
        </form>

        <p className="auth-switch">
          Already registered? <Link to="/login">Log in</Link>
        </p>
      </div>
    </div>
  )
}
