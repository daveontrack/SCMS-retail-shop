import { useEffect, useState, useCallback } from 'react'

import { apiGet, apiPost, isAuthError, getErrorMessage, setAuthToken, getAuthToken } from '../lib/api'

type BackendAuthUserDto = {
  userId: string
  username: string
  fullName: string
  roleName: string | null
}

type UserProfile = {
  userId: string
  username: string
  fullName: string
  role: string
}

function mapBackendUser(dto: BackendAuthUserDto): UserProfile {
  return {
    userId: dto.userId,
    username: dto.username,
    fullName: dto.fullName,
    role: dto.roleName || '',
  }
}

export function useAuth() {
  const [user, setUser] = useState<string>('')
  const [role, setRole] = useState<string>('')
  const [loading, setLoading] = useState(true)
  const [isAuthenticated, setIsAuthenticated] = useState(false)

  const login = useCallback(async (credentials: { username: string; password: string }) => {
    setLoading(true)
    try {
      const response = await apiPost<{ accessToken: string; user: BackendAuthUserDto }>('/api/auth/login', credentials)
      const token = response.accessToken
      if (!token) throw new Error('No token received from authentication service')

      setAuthToken(token)
      try { window.localStorage.setItem('scms_access_token', token) } catch { /* ignore */ }

      const mappedUser = mapBackendUser(response.user)
      setUser(mappedUser.userId)
      setRole(mappedUser.role)
      setIsAuthenticated(true)
      setLoading(false)
    } catch (err: any) {
      setAuthToken(null)
      try { window.localStorage.removeItem('scms_access_token') } catch { /* ignore */ }
      setIsAuthenticated(false)
      setLoading(false)
      throw err
    }
  }, [])

  const logout = useCallback(() => {
    setAuthToken(null)
    try { window.localStorage.removeItem('scms_access_token') } catch { /* ignore */ }
    setUser('')
    setRole('')
    setIsAuthenticated(false)
  }, [])

  const me = useCallback(async () => {
    setLoading(true)
    try {
      const response = await apiGet<BackendAuthUserDto>('/api/auth/me')
      const mappedUser = mapBackendUser(response)
      setUser(mappedUser.userId)
      setRole(mappedUser.role)
      setIsAuthenticated(true)
      setLoading(false)
      return true
    } catch (err: any) {
      if (isAuthError(err)) {
        setAuthToken(null)
        try { window.localStorage.removeItem('scms_access_token') } catch { /* ignore */ }
        setUser('')
        setRole('')
        setIsAuthenticated(false)
      }
      setLoading(false)
      return false
    }
  }, [])

  useEffect(() => {
    const storedToken = (() => { try { return window.localStorage.getItem('scms_access_token') } catch { return null } })()
    if (storedToken) {
      setAuthToken(storedToken)
      me().then(success => {
        if (!success) logout()
      }).catch(() => logout())
    } else {
      setIsAuthenticated(false)
      setLoading(false)
    }
  }, [me, logout])

  return { user, role, login, logout, loading, isAuthenticated }
}