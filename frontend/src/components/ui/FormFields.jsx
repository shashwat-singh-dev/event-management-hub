import { useId } from 'react'

function FieldShell({ id, label, error, hint, className, children }) {
  return (
    <div className={`field ${error ? 'field-invalid' : ''} ${className}`.trim()}>
      <label htmlFor={id}>{label}</label>
      {children}
      {error ? (
        <p className="field-message" id={`${id}-message`}>
          {error}
        </p>
      ) : (
        hint && (
          <p className="field-hint" id={`${id}-message`}>
            {hint}
          </p>
        )
      )}
    </div>
  )
}

export function TextField({ label, error, hint, className = '', ...inputProps }) {
  const id = useId()
  return (
    <FieldShell id={id} label={label} error={error} hint={hint} className={className}>
      <input id={id} aria-invalid={error ? 'true' : undefined} aria-describedby={error || hint ? `${id}-message` : undefined} {...inputProps} />
    </FieldShell>
  )
}

export function TextAreaField({ label, error, hint, className = '', rows = 4, ...inputProps }) {
  const id = useId()
  return (
    <FieldShell id={id} label={label} error={error} hint={hint} className={className}>
      <textarea id={id} rows={rows} aria-invalid={error ? 'true' : undefined} aria-describedby={error || hint ? `${id}-message` : undefined} {...inputProps} />
    </FieldShell>
  )
}

export function SelectField({ label, error, hint, className = '', children, ...selectProps }) {
  const id = useId()
  return (
    <FieldShell id={id} label={label} error={error} hint={hint} className={className}>
      <select id={id} aria-invalid={error ? 'true' : undefined} aria-describedby={error || hint ? `${id}-message` : undefined} {...selectProps}>
        {children}
      </select>
    </FieldShell>
  )
}
