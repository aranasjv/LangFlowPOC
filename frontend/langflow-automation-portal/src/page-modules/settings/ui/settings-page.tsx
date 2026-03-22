"use client";

import { useSettingsStore } from "@/entities/settings/model/useSettingsStore";
import { Card } from "@/shared/ui/card";
import { TextInput } from "@/shared/ui/input";
import { Button } from "@/shared/ui/button";
import { useEffect, useState } from "react";

export function SettingsPage() {
  const { userApiKey, chatFlowId, theme, setApiKey, setChatFlowId, setTheme } = useSettingsStore();

  const [localKey, setLocalKey] = useState("");
  const [localFlow, setLocalFlow] = useState("");
  const [localTheme, setLocalTheme] = useState<"light" | "dark" | "system">("system");
  const [mounted, setMounted] = useState(false);

  useEffect(() => {
    setLocalKey(userApiKey);
    setLocalFlow(chatFlowId);
    setLocalTheme(theme);
    setMounted(true);
  }, [userApiKey, chatFlowId, theme]);

  if (!mounted) {
    return null; // Prevents hydration mismatch
  }

  function handleSave() {
    setApiKey(localKey);
    setChatFlowId(localFlow);
    setTheme(localTheme);
    alert("Settings saved locally!");
  }

  return (
    <main style={{ maxWidth: 800, margin: "0 auto", padding: 20, display: "grid", gap: 16 }}>
      <header style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12 }}>
        <div>
          <h1 style={{ marginBottom: 6 }}>Preferences</h1>
          <p style={{ margin: 0, color: "var(--muted)" }}>
            Configure your local workspace overrides.
          </p>
        </div>
        <a href="/dashboard" style={{ textDecoration: "none" }}>
          <Button variant="ghost">&larr; Back to Dashboard</Button>
        </a>
      </header>

      <Card title="Portal Settings">
        <div style={{ display: "grid", gap: 16 }}>
          <div>
            <label style={{ display: "block", marginBottom: 6, fontWeight: 500 }}>Global API Key Override (Optional)</label>
            <p style={{ margin: "0 0 8px 0", fontSize: 13, color: "var(--muted)" }}>
              If provided, this key will be injected into all browser requests to Langflow.
            </p>
            <TextInput
              type="password"
              placeholder="sk-..."
              value={localKey}
              onChange={(e) => setLocalKey(e.target.value)}
            />
          </div>

          <div>
            <label style={{ display: "block", marginBottom: 6, fontWeight: 500 }}>Langflow Chat Assistant Flow ID</label>
            <p style={{ margin: "0 0 8px 0", fontSize: 13, color: "var(--muted)" }}>
              Target UUID of the flow backing the global Chat UI button.
            </p>
            <TextInput
              placeholder="e.g. 5eb7912d-... or leave empty to use backend default"
              value={localFlow}
              onChange={(e) => setLocalFlow(e.target.value)}
            />
          </div>

          <div>
            <label style={{ display: "block", marginBottom: 6, fontWeight: 500 }}>Color Theme</label>
            <select
              value={localTheme}
              onChange={(e) => setLocalTheme(e.target.value as "system")}
              style={{
                width: "100%",
                padding: "8px 12px",
                borderRadius: 6,
                border: "1px solid var(--border)",
                backgroundColor: "var(--background)",
                color: "var(--foreground)",
              }}
            >
              <option value="system">System Default</option>
              <option value="light">Light Mode</option>
              <option value="dark">Dark Mode</option>
            </select>
          </div>

          <Button onClick={handleSave}>Save Settings</Button>
        </div>
      </Card>
    </main>
  );
}
