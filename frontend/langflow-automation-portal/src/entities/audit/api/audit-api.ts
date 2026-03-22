import { apiFetch } from "@/shared/api/http";
import { ReviewAudit } from "@/entities/audit/model/types";

export function fetchAudits(limit = 50) {
  return apiFetch<ReviewAudit[]>(`/api/audit?limit=${limit}`);
}
