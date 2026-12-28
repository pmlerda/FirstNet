export type User = { username: string; role: string }

async function request(path: string, options?: RequestInit): Promise<Response> {
  let response: Response
  try {
    response = await fetch(`/api${path}`, { ...options, credentials: 'same-origin' })
  } catch {
    throw new Error('No se pudo conectar con la API. Verificá que esté ejecutándose.')
  }
  if (!response.ok) {
    const body = await response.json().catch(() => null)
    throw new Error(body?.message ?? (response.status === 401
      ? 'Tu sesión no está activa. Volvé a ingresar.'
      : 'No se pudo completar la solicitud. Verificá que la API esté ejecutándose.'))
  }
  return response
}

export async function post(path: string, body?: object, signal?: AbortSignal) {
  // Se obtiene un token nuevo para la identidad actual en cada operación.
  const { token } = await (await request('/auth/csrf', { signal })).json()
  return request(path, {
    method: 'POST',
    signal,
    headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token },
    body: body ? JSON.stringify(body) : undefined,
  })
}

export async function currentUser(): Promise<User | null> {
  let response: Response
  try { response = await fetch('/api/auth/me', { credentials: 'same-origin' }) }
  catch { throw new Error('No se pudo conectar con la API. Verificá que esté ejecutándose.') }
  if (response.status === 401) return null
  if (!response.ok) throw new Error('No se pudo consultar la sesión. Verificá que la API esté ejecutándose.')
  return response.json()
}
export async function login(username: string, password: string): Promise<User> {
  return (await post('/auth/login', { username, password })).json()
}
export async function logout(): Promise<void> { await post('/auth/logout') }

export type Message = { id: string; text: string; sender: string; sentAt: string }
export async function publishMessage(text: string): Promise<Message> {
  return (await post('/messages/', { text })).json()
}
export async function receivedMessages(signal?: AbortSignal): Promise<Message[]> {
  return (await request('/messages/received', { signal })).json()
}

export async function sentMessages(signal?: AbortSignal): Promise<Message[]> {
  return (await request('/messages/sent', { signal })).json()
}

export type AssistantAnswer = { answer: string; conversationToken: string | null; supportsHistory: boolean; provider: string; interactionId: string | null }
export async function askTpiAssistant(question: string, conversationToken: string | null): Promise<AssistantAnswer> {
  return (await post('/assistant/tpi/ask', { question, conversationToken })).json()
}
