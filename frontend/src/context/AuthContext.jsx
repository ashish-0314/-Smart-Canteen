import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import authApi from '../services/authApi.js'

const AuthContext = createContext(null)
const storageKey = 'smart-canteen-auth'

function readSession() {
  try {
    return JSON.parse(sessionStorage.getItem(storageKey))
  } catch {
    return null
  }
}

export function AuthProvider({ children }) {
  const [session, setSession] = useState(readSession)
  const [isInitializing, setIsInitializing] = useState(Boolean(session?.accessToken))

  const saveSession = useCallback((nextSession) => {
    if (nextSession) sessionStorage.setItem(storageKey, JSON.stringify(nextSession))
    else sessionStorage.removeItem(storageKey)
    setSession(nextSession)
  }, [])

  useEffect(() => {
    if (!session?.accessToken) {
      setIsInitializing(false)
      return
    }

    let active = true
    authApi.profile()
      .then(({ data }) => active && saveSession({ ...session, user: data }))
      .catch(() => active && saveSession(null))
      .finally(() => active && setIsInitializing(false))
    return () => { active = false }
  }, []) // Validate the restored tab session once on application startup.

  const authenticate = useCallback(async (operation, credentials) => {
    const { data } = await operation(credentials)
    saveSession(data)
    return data.user
  }, [saveSession])

  const value = useMemo(() => ({
    user: session?.user ?? null,
    accessToken: session?.accessToken ?? null,
    isInitializing,
    login: (credentials) => authenticate(authApi.login, credentials),
    register: (details) => authenticate(authApi.register, details),
    logout: () => saveSession(null),
  }), [authenticate, isInitializing, saveSession, session])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside AuthProvider')
  return context
}
