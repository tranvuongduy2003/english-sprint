const apiUrl = import.meta.env.VITE_API_URL

function resolveApiUrl(): string {
  if (typeof apiUrl === 'string' && apiUrl.length > 0) {
    return apiUrl.replace(/\/$/, '')
  }

  return 'https://localhost:8000'
}

export const env = {
  apiUrl: resolveApiUrl(),
} as const

export function buildApiUrl(path: string): string {
  const normalizedPath = path.startsWith('/') ? path : `/${path}`
  return `${env.apiUrl}${normalizedPath}`
}
