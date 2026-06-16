import { HubConnectionBuilder, LogLevel, type HubConnection } from "@microsoft/signalr";
import { API_URL } from "@/api/client";

export function createIncomeHubConnection(accessTokenFactory: () => string | null): HubConnection {
  return new HubConnectionBuilder()
    .withUrl(`${API_URL}/hubs/income`, {
      accessTokenFactory: () => accessTokenFactory() ?? "",
    })
    .withAutomaticReconnect() // SignalR resuelve la reconexión solo, no se reimplementa a mano
    .configureLogging(LogLevel.Warning)
    .build();
}
