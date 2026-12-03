import { useState } from 'react'
import Alert from '../../components/ui/Alert'
import Button from '../../components/ui/Button'
import { TextField } from '../../components/ui/FormFields'
import { PageLoader } from '../../components/ui/Spinner'
import { useAuth } from '../../context/useAuth'
import { useToast } from '../../context/useToast'
import { useApi } from '../../hooks/useApi'
import { getErrorMessage, getFieldErrors } from '../../services/apiClient'
import { profileService } from '../../services/profileService'
import { formatDate } from '../../utils/format'
import { ROLE_LABELS, primaryRole } from '../../utils/roles'
import { PASSWORD_HINT, passwordProblem } from '../../utils/validation'

function DetailsForm({ profile, onSaved }) {
  const { updateUser } = useAuth()
  const toast = useToast()
  const [form, setForm] = useState({ fullName: profile.fullName, phoneNumber: profile.phoneNumber ?? '' })
  const [errors, setErrors] = useState({})
  const [saving, setSaving] = useState(false)

  const update = (field) => (event) => setForm((current) => ({ ...current, [field]: event.target.value }))

  const onSubmit = async (event) => {
    event.preventDefault()
    if (form.fullName.trim().length < 2) {
      setErrors({ fullName: 'Enter your full name.' })
      return
    }

    setErrors({})
    setSaving(true)
    try {
      const saved = await profileService.update({ fullName: form.fullName.trim(), phoneNumber: form.phoneNumber.trim() || null })
      updateUser({ fullName: saved.fullName })
      toast.success('Your profile was updated.')
      onSaved()
    } catch (error) {
      const fields = getFieldErrors(error)
      setErrors(fields)
      if (Object.keys(fields).length === 0) toast.error(getErrorMessage(error))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="card" onSubmit={onSubmit} noValidate>
      <h2 className="section-heading">Your details</h2>
      <TextField label="Full name" value={form.fullName} onChange={update('fullName')} error={errors.fullName} autoComplete="name" />
      <TextField label="Phone number" type="tel" value={form.phoneNumber} onChange={update('phoneNumber')} error={errors.phoneNumber} hint="Optional" autoComplete="tel" />
      <TextField label="Email" value={profile.email} disabled hint="Your email is your login name. Ask an administrator to change it." />
      <Button type="submit" loading={saving}>
        Save changes
      </Button>
    </form>
  )
}

function PasswordForm() {
  const toast = useToast()
  const empty = { currentPassword: '', newPassword: '', confirm: '' }
  const [form, setForm] = useState(empty)
  const [errors, setErrors] = useState({})
  const [saving, setSaving] = useState(false)

  const update = (field) => (event) => setForm((current) => ({ ...current, [field]: event.target.value }))

  const onSubmit = async (event) => {
    event.preventDefault()

    const problems = {}
    if (!form.currentPassword) problems.currentPassword = 'Enter your current password.'
    const weak = passwordProblem(form.newPassword)
    if (weak) problems.newPassword = weak
    if (form.confirm !== form.newPassword) problems.confirm = 'The passwords do not match.'
    setErrors(problems)
    if (Object.keys(problems).length > 0) return

    setSaving(true)
    try {
      await profileService.changePassword({ currentPassword: form.currentPassword, newPassword: form.newPassword })
      toast.success('Your password was changed.')
      setForm(empty)
    } catch (error) {
      const fields = getFieldErrors(error)
      setErrors(fields)
      if (Object.keys(fields).length === 0) toast.error(getErrorMessage(error))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="card" onSubmit={onSubmit} noValidate>
      <h2 className="section-heading">Change password</h2>
      <TextField label="Current password" type="password" value={form.currentPassword} onChange={update('currentPassword')} error={errors.currentPassword} autoComplete="current-password" />
      <TextField label="New password" type="password" value={form.newPassword} onChange={update('newPassword')} error={errors.newPassword} hint={PASSWORD_HINT} autoComplete="new-password" />
      <TextField label="Confirm new password" type="password" value={form.confirm} onChange={update('confirm')} error={errors.confirm} autoComplete="new-password" />
      <Button type="submit" loading={saving}>
        Change password
      </Button>
    </form>
  )
}

export default function Profile() {
  const profile = useApi(profileService.get)

  return (
    <div className="page">
      <h1 className="page-title">My profile</h1>
      {profile.data && (
        <p className="muted">
          {ROLE_LABELS[primaryRole(profile.data.roles)] ?? 'Account'} &middot; member since {formatDate(profile.data.createdAtUtc)}
        </p>
      )}

      {profile.error && <Alert tone="error">{getErrorMessage(profile.error, 'Could not load your profile.')}</Alert>}
      {profile.loading && !profile.data && <PageLoader label="Loading your profile..." />}

      {profile.data && (
        <div className="grid grid-2 spaced">
          <DetailsForm key={profile.data.id} profile={profile.data} onSaved={profile.reload} />
          <PasswordForm />
        </div>
      )}
    </div>
  )
}
