const KEY = 'ems.auth'

/** Returns the saved login ({ token, expiresAtUtc, user }) or null if there is none or it has expired. */
export function loadAuth() {
  try {
    const raw = localStorage.getItem(KEY)
    if (!raw) return null

    const data = JSON.parse(raw)
    if (!data?.token || !data?.expiresAtUtc || !data?.user) return null

    if (new Date(data.expiresAtUtc).getTime() <= Date.now()) {
      localStorage.removeItem(KEY)
      return null
    }
    return data
  } catch {
    return null
  }
}

export function saveAuth(data) {
  try {
    localStorage.setItem(KEY, JSON.stringify(data))
  } catch {
    // Storage can be unavailable (private mode). The app still works until the page is refreshed.
  }
}

export function clearAuth() {
  try {
    localStorage.removeItem(KEY)
  } catch {
    // Nothing to clear.
  }
}

export function getToken() {
  return loadAuth()?.token ?? null
}
