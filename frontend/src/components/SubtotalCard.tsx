import { Card, CardHeader, CardTitle, CardContent } from "@/components/ui/card";

interface SubtotalCardProps {
  amount?: number;
  currency?: string;
  transactionCount?: number;
  isLoading: boolean;
}

export function SubtotalCard({ amount, currency, transactionCount, isLoading }: SubtotalCardProps) {
  return (
    <Card>
      <CardHeader>
        <CardTitle>Subtotal de ingresos</CardTitle>
      </CardHeader>
      <CardContent>
        {isLoading ? (
          <div className="h-10 w-48 animate-pulse rounded bg-muted" />
        ) : (
          <>
            <p className="text-4xl font-bold tracking-tight transition-all">
              {new Intl.NumberFormat("es-AR", { style: "currency", currency: currency || "ARS" }).format(amount ?? 0)}
            </p>
            <p className="mt-1 text-sm text-muted-foreground">
              {transactionCount ?? 0} transacción{transactionCount === 1 ? "" : "es"} en el período
            </p>
          </>
        )}
      </CardContent>
    </Card>
  );
}
