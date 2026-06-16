import { useQuery } from "@tanstack/react-query";
import { getSubtotal } from "@/api/income";

export function useSubtotal(from: string, to: string) {
  return useQuery({
    queryKey: ["subtotal", from, to],
    queryFn: () => getSubtotal(from, to),
  });
}
