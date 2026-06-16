import { useEffect, useRef } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { createIncomeHubConnection } from "@/realtime/signalrConnection";
import { useAuth } from "@/context/AuthContext";

/**
 * Se suscribe una sola vez al hub de SignalR. Cuando el servidor emite
 * "SubtotalActualizado", simplemente invalidamos la query de TanStack;
 * la API/BD sigue siendo la única fuente de verdad, evitando mantener
 * dos estados del subtotal sincronizados a mano.
 */
export function useIncomeRealtime() {
  const queryClient = useQueryClient();
  const { accessToken, isAuthenticated } = useAuth();
  const accessTokenRef = useRef(accessToken);
  accessTokenRef.current = accessToken;

  useEffect(() => {
    if (!isAuthenticated) return;

    const connection = createIncomeHubConnection(() => accessTokenRef.current);

    connection.on("SubtotalActualizado", () => {
      queryClient.invalidateQueries({ queryKey: ["subtotal"] });
    });

    connection.start().catch((err) => console.error("Error conectando a SignalR:", err));

    return () => {
      connection.stop();
    };
    // Se reconecta solo si cambia el estado de autenticación, no en cada
    // renovación de access token (accessTokenRef ya resuelve eso sin reconectar).
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isAuthenticated, queryClient]);
}
