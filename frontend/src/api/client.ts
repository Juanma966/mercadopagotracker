const API_URL = import.meta.env.VITE_API_URL || "http://localhost:5000";

let currentAccessToken: string | null = null;
let onTokenRefreshed: ((token: string | null) => void) | null = null;

/** Llamado por AuthContext para mantener sincronizado el token usado en cada request. */
export function setAccessToken(token: string | null) {
  currentAccessToken = token;
}

/** Permite que AuthContext reaccione cuando este módulo logra refrescar el token solo. */
export function setOnTokenRefreshed(callback: (token: string | null) => void) {
  onTokenRefreshed = callback;
}

async function refreshAccessToken(): Promise<string | null> {
  try {
    const res = await fetch(`${API_URL}/api/auth/refresh`, {
      method: "POST",
      credentials: "include", // imprescindible: envía la cookie httpOnly del refresh token
    });

    if (!res.ok) return null;

    const data: { accessToken: string } = await res.json();
    return data.accessToken;
  } catch {
    return null;
  }
}

interface RequestOptions extends RequestInit {
  skipAuth?: boolean;
}

/**
 * Wrapper de fetch: agrega el access token en memoria, y si la respuesta es 401
 * intenta un refresh silencioso una sola vez antes de reintentar la request original.
 */
export async function apiFetch(path: string, options: RequestOptions = {}): Promise<Response> {
  const { skipAuth, headers, ...rest } = options;

  const buildHeaders = () => ({
    "Content-Type": "application/json",
    ...(skipAuth || !currentAccessToken ? {} : { Authorization: `Bearer ${currentAccessToken}` }),
    ...headers,
  });

  let response = await fetch(`${API_URL}${path}`, {
    ...rest,
    headers: buildHeaders(),
    credentials: "include",
  });

  if (response.status === 401 && !skipAuth) {
    const newToken = await refreshAccessToken();

    if (newToken) {
      currentAccessToken = newToken;
      onTokenRefreshed?.(newToken);

      response = await fetch(`${API_URL}${path}`, {
        ...rest,
        headers: buildHeaders(),
        credentials: "include",
      });
    }
  }

  return response;
}

export { API_URL };
