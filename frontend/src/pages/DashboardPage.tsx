import { useState } from "react";
import { SubtotalCard } from "@/components/SubtotalCard";
import { DateRangeFilter, type DateRange } from "@/components/DateRangeFilter";
import { useSubtotal } from "@/hooks/useSubtotal";
import { useIncomeRealtime } from "@/hooks/useIncomeRealtime";
import { useAuth } from "@/context/AuthContext";
import { Button } from "@/components/ui/button";

function hoyComoString(): string {
  return new Date().toISOString().slice(0, 10);
}

function inicioDeMesComoString(): string {
  const fecha = new Date();
  fecha.setDate(1);
  return fecha.toISOString().slice(0, 10);
}

export function DashboardPage() {
  const { logout } = useAuth();
  const [range, setRange] = useState<DateRange>({
    from: inicioDeMesComoString(),
    to: hoyComoString(),
  });

  useIncomeRealtime(); // se suscribe una vez; invalida la query de subtotal cuando llega un nuevo ingreso

  const { data: subtotal, isLoading } = useSubtotal(range.from, range.to);

  return (
    <div className="min-h-screen bg-muted/30 p-6">
      <div className="mx-auto max-w-3xl space-y-6">
        <div className="flex items-center justify-between">
          <h1 className="text-xl font-semibold">Ingresos de Mercado Pago</h1>
          <Button variant="outline" onClick={logout}>Cerrar sesión</Button>
        </div>

        <DateRangeFilter value={range} onChange={setRange} />

        <SubtotalCard
          amount={subtotal?.total}
          currency={subtotal?.moneda}
          transactionCount={subtotal?.cantidadTransacciones}
          isLoading={isLoading}
        />
      </div>
    </div>
  );
}
