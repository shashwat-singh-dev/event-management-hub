export const PASSWORD_HINT = 'At least 8 characters, with an uppercase letter, a lowercase letter and a number.'

/** Returns an error message, or '' when the password meets the rules. */
export function passwordProblem(password) {
  if (password.length < 8) return PASSWORD_HINT
  if (!/[a-z]/.test(password) || !/[A-Z]/.test(password) || !/\d/.test(password)) return PASSWORD_HINT
  return ''
}
