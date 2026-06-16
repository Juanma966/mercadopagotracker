import { apiFetch, API_URL } from "./client";

export interface TokenResponse {
  accessToken: string;
  expiresIn: number;
}

export async function login(email: string, password: string): Promise<TokenResponse> {
  const res = await apiFetch("/api/auth/login", {
    method: "POST",
    body: JSON.stringify({ email, password }),
    skipAuth: true,
  });

  if (!res.ok) {
    throw new Error("Email o contraseña incorrectos.");
  }

  return res.json();
}

/** Usado al montar la app: intenta restaurar sesión vía la cookie httpOnly. */
export async function refreshSilently(): Promise<TokenResponse | null> {
  try {
    const res = await fetch(`${API_URL}/api/auth/refresh`, {
      method: "POST",
      credentials: "include",
    });

    if (!res.ok) return null;
    return res.json();
  } catch {
    return null;
  }
}

export async function logout(): Promise<void> {
  await apiFetch("/api/auth/logout", { method: "POST" });
}
