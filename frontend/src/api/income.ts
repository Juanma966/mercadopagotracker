import { apiFetch } from "./client";

export interface SubtotalDto {
  total: number;
  moneda: string;
  desde: string;
  hasta: string;
  cantidadTransacciones: number;
}

export async function getSubtotal(from: string, to: string): Promise<SubtotalDto> {
  const res = await apiFetch(`/api/income/subtotal?from=${from}&to=${to}`);

  if (!res.ok) {
    throw new Error("No se pudo obtener el subtotal de ingresos.");
  }

  return res.json();
}
