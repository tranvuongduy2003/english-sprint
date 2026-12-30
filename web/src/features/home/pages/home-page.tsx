import { PageTitle } from '@/app/components/page-title'
import { useAuthStore } from '@/store/auth-store'

export function HomePage() {
  const displayName = useAuthStore((state) => state.displayName)

  return (
    <>
      <PageTitle title="Home" />
      <h1 className="text-foreground text-3xl font-bold tracking-tight">
        Welcome back{displayName ? `, ${displayName}` : ''}
      </h1>
    </>
  )
}
