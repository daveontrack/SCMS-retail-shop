import type { AppApi } from '../types'

export function SettingsPage({ app }: { app: AppApi }) {
  const { profile, role, close, show, setProfile, money } = app

  if (!profile) return <div className="p-5 text-sm text-[#526359]">Profile not available.</div>

  return (
    <section className="max-w-xl p-5">
      <h2 className="text-xl font-bold">{profile.Name}</h2>
      <p className="my-2 text-sm text-[#526358]">{role} · @{profile.Username}</p>
      <button className="rounded-lg border border-[#cfe3cf] bg-white px-4 py-2 text-sm" onClick={() => show()}>Edit profile</button>
    </section>
  )
}
export default SettingsPage