import { apiFetch } from "@/shared/api/http";

export function sendChatMessage(message: string, sessionId: string, flowId: string) {
  return apiFetch<{ message: string }>(
    "/api/chat",
    {
      method: "POST",
      body: JSON.stringify({ message, sessionId, flowId })
    }
  );
}
