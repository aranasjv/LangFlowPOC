"use client";

import { useEffect, useMemo, useState } from "react";
import { cloneFlowFromTemplate, createFlow, fetchFlows } from "@/entities/flow/api/flow-api";
import type { FlowSummary } from "@/entities/flow/model/types";
import { FlowCreateForm } from "@/features/flow-create/ui/flow-create-form";
import { FlowList } from "@/features/flow-list/ui/flow-list";
import { DailyJobTrigger } from "@/features/job-trigger/ui/daily-job-trigger";
import { Button } from "@/shared/ui/button";
import { Card } from "@/shared/ui/card";
import { TextInput } from "@/shared/ui/input";
import { useSignalR } from "@/shared/api/useSignalR";
import { env } from "@/shared/config/env";
import { useSettingsStore } from "@/entities/settings/model/useSettingsStore";

export function AutomationDashboard() {
  const globalApiKey = useSettingsStore((state) => state.userApiKey);
  const [apiKey, setApiKey] = useState("");
  
  // Hydrate empty API key input from global settings if available
  useEffect(() => {
    if (globalApiKey && !apiKey) {
      setApiKey(globalApiKey);
    }
  }, [globalApiKey, apiKey]);

  const [search, setSearch] = useState("");
  const [includeExamples, setIncludeExamples] = useState(false);
  const [flows, setFlows] = useState<FlowSummary[]>([]);
  const [status, setStatus] = useState("Load templates to get started.");
  const [loading, setLoading] = useState(false);

  const connection = useSignalR(`${env.automationApiBaseUrl}/hubs/automation`);

  useEffect(() => {
    if (!connection) return;

    const onWebhookReceived = (payload: { commitsQueued: number }) => {
      setStatus(`Live Webhook: System explicitly queued ${payload.commitsQueued} commit(s) from GitLab!`);
    };

    connection.on("WebhookReceived", onWebhookReceived);
    return () => {
      connection.off("WebhookReceived", onWebhookReceived);
    };
  }, [connection]);

  const langflowBrowserUrl = useMemo(() => "http://localhost:7860", []);

  async function load() {
    setLoading(true);
    setStatus(includeExamples ? "Loading all flows (including examples)..." : "Loading clone-safe templates...");
    try {
      const result = await fetchFlows(apiKey, includeExamples);
      setFlows(result);
      const safeCount = result.filter((flow) => !flow.isExample).length;
      const sampleCount = result.length - safeCount;
      setStatus(
        includeExamples
          ? `Loaded ${result.length} flow(s): ${safeCount} clone-safe, ${sampleCount} examples.`
          : `Loaded ${result.length} clone-safe template(s).`
      );
    } catch (error) {
      setStatus(error instanceof Error ? error.message : "Failed to load flows.");
    } finally {
      setLoading(false);
    }
  }

  async function onCreate(input: { name: string; description?: string }) {
    setStatus("Creating flow...");
    try {
      const result = await createFlow(input, apiKey);
      setStatus(result.message);
      await load();
    } catch (error) {
      setStatus(error instanceof Error ? error.message : "Failed to create flow.");
    }
  }

  async function onClone(flow: FlowSummary) {
    if (flow.isExample) {
      setStatus("Built-in example templates are blocked. Clone from a team-owned flow instead.");
      return;
    }

    setStatus(`Cloning from ${flow.name}...`);
    try {
      const result = await cloneFlowFromTemplate(
        {
          templateFlowId: flow.id,
          name: `${flow.name} (Automation Copy)`,
          description: `Cloned from ${flow.id}`
        },
        apiKey
      );
      setStatus(result.message);
      if (result.flow?.id) {
        window.open(`${langflowBrowserUrl}/flow/${encodeURIComponent(result.flow.id)}`, "_blank");
      }

      await load();
    } catch (error) {
      setStatus(error instanceof Error ? error.message : "Failed to clone flow.");
    }
  }

  function onOpen(flowId: string) {
    window.open(`${langflowBrowserUrl}/flow/${encodeURIComponent(flowId)}`, "_blank");
  }

  const filteredFlows = useMemo(() => {
    const term = search.trim().toLowerCase();
    if (!term) {
      return flows;
    }

    return flows.filter(
      (flow) =>
        flow.name.toLowerCase().includes(term) ||
        (flow.description ?? "").toLowerCase().includes(term) ||
        flow.id.toLowerCase().includes(term)
    );
  }, [flows, search]);

  return (
    <main style={{ maxWidth: 1200, margin: "0 auto", padding: 20, display: "grid", gap: 16 }}>
      <header style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12 }}>
        <div>
          <h1 style={{ marginBottom: 6 }}>Langflow Automation Framework</h1>
          <p style={{ margin: 0, color: "var(--muted)" }}>
            Base dashboard for flow operations and long-running team automation jobs.
          </p>
        </div>
        <div style={{ display: "flex", gap: 8 }}>
          <a href="/audit" style={{ textDecoration: "none" }}>
            <Button variant="ghost">Audit Log</Button>
          </a>
          <a href="/settings" style={{ textDecoration: "none" }}>
            <Button variant="ghost">Settings</Button>
          </a>
          <a href={langflowBrowserUrl} target="_blank" rel="noreferrer">
            <Button variant="ghost">Open Langflow</Button>
          </a>
        </div>
      </header>

      <Card title="Connection">
        <div style={{ display: "grid", gap: 10 }}>
          <TextInput
            placeholder="Langflow x-api-key (optional if backend .env already has it)"
            value={apiKey}
            onChange={(event) => setApiKey(event.target.value)}
          />
          <label style={{ display: "flex", gap: 8, alignItems: "center", color: "var(--muted)" }}>
            <input
              type="checkbox"
              checked={includeExamples}
              onChange={(event) => setIncludeExamples(event.target.checked)}
            />
            Include built-in example flows (not clone-safe)
          </label>
          <div style={{ display: "flex", gap: 8 }}>
            <Button onClick={load} disabled={loading}>
              {loading ? "Loading..." : "Load Flows"}
            </Button>
            <DailyJobTrigger onDone={setStatus} />
          </div>
          <p style={{ marginBottom: 0, color: "var(--muted)" }}>{status}</p>
        </div>
      </Card>

      <div style={{ display: "grid", gridTemplateColumns: "1fr 2fr", gap: 12 }}>
        <Card title="Create Flow">
          <FlowCreateForm onSubmit={onCreate} />
        </Card>

        <Card title="Flow Templates">
          <div style={{ display: "grid", gap: 10 }}>
            <TextInput
              placeholder="Search by name, description, or flow ID"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
            <FlowList flows={filteredFlows} onClone={onClone} onOpen={onOpen} />
          </div>
        </Card>
      </div>
    </main>
  );
}
