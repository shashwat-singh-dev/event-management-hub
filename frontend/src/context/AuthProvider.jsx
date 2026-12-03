import { useCallback, useEffect, useMemo, useState } from 'react'
import { AuthContext } from './authContext'
import { authService } from '../services/authService'
import { setUnauthorizedHandler } from '../services/apiClient'
import { clearAuth, loadAuth, saveAuth } from '../utils/storage'

const EXPIRED_MESSAGE = 'Your session has expired or your access changed. Please log in again.'

export default function AuthProvider({ children }) {
  // Start from whatever login was saved in the browser, then confirm it with the server below.
  const [session, setSession] = useState(() => loadAuth())
  const [checking, setChecking] = useState(() => loadAuth() !== null)
  const [notice, setNotice] = useState(null)

  const endSession = useCallback((message) => {
    clearAuth()
    setSession(null)
    setNotice(typeof message === 'string' ? message : null)
  }, [])

  // The API client calls this whenever the server rejects our token.
  useEffect(() => {
    setUnauthorizedHandler(() => endSession(EXPIRED_MESSAGE))
    return () => setUnauthorizedHandler(null)
  }, [endSession])

  // On first load, ask the server who we are. This refreshes the user's roles
  // and logs us out if the saved token is no longer valid.
  useEffect(() => {
    if (!checking) return undefined

    let cancelled = false
    authService
      .me()
      .then((user) => {
        if (cancelled) return
        const saved = loadAuth()
        if (saved) {
          const next = { ...saved, user }
          saveAuth(next)
          setSession(next)
        }
      })
      .catch(() => {
        // A 401 is handled by the API client. Other errors (server offline) keep the saved login.
      })
      .finally(() => {
        if (!cancelled) setChecking(false)
      })

    return () => {
      cancelled = true
    }
  }, [checking])

  // Log out automatically when the token's lifetime ends while the page is open.
  const expiresAt = session?.expiresAtUtc
  useEffect(() => {
    if (!expiresAt) return undefined
    const delay = Math.max(new Date(expiresAt).getTime() - Date.now(), 0)
    const timer = setTimeout(() => endSession('Your session has expired. Please log in again.'), delay)
    return () => clearTimeout(timer)
  }, [expiresAt, endSession])

  const startSession = useCallback((data) => {
    const next = { token: data.token, expiresAtUtc: data.expiresAtUtc, user: data.user }
    saveAuth(next)
    setSession(next)
    setNotice(null)
    return data.user
  }, [])

  const login = useCallback(
    async (email, password) => startSession(await authService.login(email, password)),
    [startSession],
  )

  const register = useCallback(
    async (fullName, email, password) =>
      startSession(await authService.register(fullName, email, password)),
    [startSession],
  )

  // Lets the profile page update the name shown in the top bar without logging in again.
  const updateUser = useCallback((changes) => {
    const saved = loadAuth()
    if (!saved) return
    const next = { ...saved, user: { ...saved.user, ...changes } }
    saveAuth(next)
    setSession(next)
  }, [])

  const logout = useCallback(() => endSession(null), [endSession])
  const clearNotice = useCallback(() => setNotice(null), [])

  const value = useMemo(() => {
    const user = session?.user ?? null
    return {
      user,
      isAuthenticated: session !== null,
      loading: checking,
      expiresAtUtc: session?.expiresAtUtc ?? null,
      notice,
      clearNotice,
      login,
      register,
      logout,
      updateUser,
      hasRole: (...roles) => roles.some((role) => user?.roles?.includes(role)),
    }
  }, [session, checking, notice, clearNotice, login, register, logout, updateUser])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
