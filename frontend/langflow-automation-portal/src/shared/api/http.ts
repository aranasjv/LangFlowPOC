import { env } from "@/shared/config/env";

export async function apiFetch<T>(
  path: string,
  init?: RequestInit,
  apiKey?: string
): Promise<T> {
  const headers = new Headers(init?.headers);
  headers.set("Content-Type", "application/json");

  if (apiKey?.trim()) {
    headers.set("X-Langflow-Api-Key", apiKey.trim());
  }

  const response = await fetch(`${env.automationApiBaseUrl}${path}`, {
    ...init,
    headers,
    cache: "no-store"
  });

  const body = await response.json().catch(() => ({}));
  if (!response.ok) {
    const detail =
      typeof body?.detail === "string"
        ? body.detail
        : typeof body?.message === "string"
          ? body.message
          : `Request failed (${response.status})`;
    throw new Error(detail);
  }

  return body as T;
}
