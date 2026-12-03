const BASE = (import.meta as unknown as { env: Record<string, string | undefined> }).env.VITE_API_URL
  ?? 'http://localhost:5080'

export function getToken(): string | null {
  return localStorage.getItem('erp_token')
}

export async function api<T>(path: string, options: RequestInit = {}): Promise<T> {
  const token = getToken()
  const res = await fetch(`${BASE}/api/v1${path}`, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(options.headers ?? {}),
    },
  })
  if (!res.ok) {
    const body = await res.json().catch(() => ({}))
    throw new Error((body as { error?: string }).error ?? `request failed: ${res.status}`)
  }
  return res.json() as Promise<T>
}
