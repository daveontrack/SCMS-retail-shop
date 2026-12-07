import { useState } from 'react'
import Brand from '../components/Brand'
import { control, primary, roles } from '../constants'
import { useAuth } from '../hooks/useAuth'

export function LoginPage({ onLogout }: { onLogout?: () => void }) {
  const { login, loading } = useAuth()
  const [error, setError] = useState('')
  return (
    <main className="grid min-h-screen place-items-center bg-[#173d2a] p-5">
      <section className="rounded-xl border border-[#e2e9e2] bg-white shadow-[0_2px_4px_#173d2a06] w-full max-w-md p-7">
        <Brand dark />
        <h1 className="mt-7 text-2xl font-bold">Sign in to SCMS</h1>
        <p className="mt-2 text-sm text-[#526359]">Addis Ababa retail workspace</p>
        <form
          className="mt-5 grid gap-3"
          onSubmit={async (e) => {
            e.preventDefault()
            const f = new FormData(e.currentTarget)
            setError('')
            try {
              await login({ username: String(f.get('username') || ''), password: String(f.get('password') || '') })
            } catch {
              setError('Invalid username or password, or account is inactive.')
            }
          }}
        >
          <label className="grid gap-1 text-sm">
            Username
            <input name="username" required className={control} />
          </label>
          <label className="grid gap-1 text-sm">
            Password
            <input name="password" type="password" required className={control} />
          </label>
          {error && <p role="alert" className="text-sm text-red-800">{error}</p>}
          <button className={primary} disabled={loading}>{loading ? 'Signing in...' : 'Sign in'}</button>
        </form>
      </section>
    </main>
  )
}
export default LoginPage
