import { apiFetch } from "@/shared/api/http";
import type { FlowOperationResult, FlowSummary } from "@/entities/flow/model/types";

export function fetchFlows(apiKey?: string, includeExamples = false) {
  const query = includeExamples ? "?includeExamples=true" : "";
  return apiFetch<FlowSummary[]>(`/api/automation/flows${query}`, undefined, apiKey);
}

export function createFlow(input: { name: string; description?: string }, apiKey?: string) {
  return apiFetch<FlowOperationResult>(
    "/api/automation/flows",
    {
      method: "POST",
      body: JSON.stringify(input)
    },
    apiKey
  );
}

export function cloneFlowFromTemplate(
  input: { templateFlowId: string; name?: string; description?: string },
  apiKey?: string
) {
  return apiFetch<FlowOperationResult>(
    "/api/automation/flows/clone",
    {
      method: "POST",
      body: JSON.stringify(input)
    },
    apiKey
  );
}
