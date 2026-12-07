import { useEffect, useState, useCallback } from 'react'

import { api } from '../lib/api'

type BackendAuthUserDto = {
  userId: string
  username: string
  fullName: string
  roleName: string | null
}

export function useAuth() {
  const [user, setUser] = useState<string>('')
  const [role, setRole] = useState<string>('')
  const [loading, setLoading] = useState(true)
  const [isAuthenticated, setIsAuthenticated] = useState(false)

  const login = useCallback(async (credentials: { username: string; password: string }) => {
    setLoading(true)
    try {
      const response = await api.post<{ accessToken: string; user: BackendAuthUserDto }>('/api/auth/login', credentials)
      const token = response.accessToken
      if (!token) throw new Error('No token received')
      try { window.localStorage.setItem('scms_access_token', token) } catch { /* ignore */ }
      setUser(response.user.userId)
      setRole(response.user.roleName || '')
      setIsAuthenticated(true)
      setLoading(false)
    } catch (err) {
      try { window.localStorage.removeItem('scms_access_token') } catch { /* ignore */ }
      setIsAuthenticated(false)
      setLoading(false)
      throw err
    }
  }, [])

  const logout = useCallback(() => {
    try { window.localStorage.removeItem('scms_access_token') } catch { /* ignore */ }
    setUser('')
    setRole('')
    setIsAuthenticated(false)
  }, [])

  const me = useCallback(async () => {
    setLoading(true)
    try {
      const response = await api.get<BackendAuthUserDto>('/api/auth/me')
      setUser(response.userId)
      setRole(response.roleName || '')
      setIsAuthenticated(true)
      setLoading(false)
      return true
    } catch (err) {
      try { window.localStorage.removeItem('scms_access_token') } catch { /* ignore */ }
      setUser('')
      setRole('')
      setIsAuthenticated(false)
      setLoading(false)
      return false
    }
  }, [])

  useEffect(() => {
    const storedToken = (() => { try { return window.localStorage.getItem('scms_access_token') } catch { return null } })()
    if (storedToken) {
      me().then(success => { if (!success) logout() }).catch(() => logout())
    } else {
      setIsAuthenticated(false)
      setLoading(false)
    }
  }, [me, logout])

  return { user, setUser, role, login, logout, loading, isAuthenticated, me }
}
