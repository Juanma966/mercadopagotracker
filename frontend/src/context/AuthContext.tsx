import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import { login as loginRequest, logout as logoutRequest, refreshSilently } from "@/api/auth";
import { setAccessToken as setClientAccessToken, setOnTokenRefreshed } from "@/api/client";

interface AuthContextValue {
  accessToken: string | null;
  isLoading: boolean;
  isAuthenticated: boolean;
  login: (email: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  // El access token vive SOLO en memoria (este estado de React). Nunca se
  // guarda en localStorage/sessionStorage. Al recargar la página, se pierde
  // y se intenta recuperar la sesión vía el refresh token (cookie httpOnly).
  const [accessToken, setAccessToken] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    setOnTokenRefreshed((token) => {
      setAccessToken(token);
      setClientAccessToken(token);
    });

    refreshSilently()
      .then((result) => {
        if (result) {
          setAccessToken(result.accessToken);
          setClientAccessToken(result.accessToken);
        }
      })
      .finally(() => setIsLoading(false));
  }, []);

  async function handleLogin(email: string, password: string) {
    const result = await loginRequest(email, password);
    setAccessToken(result.accessToken);
    setClientAccessToken(result.accessToken);
  }

  async function handleLogout() {
    await logoutRequest();
    setAccessToken(null);
    setClientAccessToken(null);
  }

  return (
    <AuthContext.Provider
      value={{
        accessToken,
        isLoading,
        isAuthenticated: accessToken !== null,
        login: handleLogin,
        logout: handleLogout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth debe usarse dentro de un AuthProvider.");
  return ctx;
}
