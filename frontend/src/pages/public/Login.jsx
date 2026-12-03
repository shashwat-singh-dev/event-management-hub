import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import Alert from '../../components/ui/Alert'
import Button from '../../components/ui/Button'
import { TextField } from '../../components/ui/FormFields'
import { useAuth } from '../../context/useAuth'
import { getErrorMessage } from '../../services/apiClient'
import { canVisit, homePathFor } from '../../utils/roles'

export default function Login() {
  const { login, notice } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()

  const [form, setForm] = useState({ email: '', password: '' })
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  const update = (field) => (event) => setForm((current) => ({ ...current, [field]: event.target.value }))

  const onSubmit = async (event) => {
    event.preventDefault()
    setError('')
    setSubmitting(true)

    try {
      const user = await login(form.email.trim(), form.password)

      // Return to the page the user originally wanted, if their role may open it.
      const from = location.state?.from?.pathname
      navigate(from && canVisit(from, user.roles) ? from : homePathFor(user.roles), { replace: true })
    } catch (err) {
      setError(getErrorMessage(err, 'Could not log in. Please try again.'))
      setSubmitting(false)
    }
  }

  return (
    <div className="auth-page">
      <div className="card auth-card">
        <h1>Welcome back</h1>
        <p className="muted">Log in to book events or manage them.</p>

        {notice && <Alert tone="warning">{notice}</Alert>}
        {error && <Alert tone="error">{error}</Alert>}

        <form onSubmit={onSubmit} noValidate>
          <TextField label="Email" type="email" autoComplete="email" value={form.email} onChange={update('email')} required />
          <TextField label="Password" type="password" autoComplete="current-password" value={form.password} onChange={update('password')} required />
          <Button type="submit" loading={submitting} disabled={!form.email || !form.password} className="btn-block">
            Log in
          </Button>
        </form>

        <p className="auth-switch">
          New here? <Link to="/register">Create an account</Link>
        </p>
      </div>
    </div>
  )
}
