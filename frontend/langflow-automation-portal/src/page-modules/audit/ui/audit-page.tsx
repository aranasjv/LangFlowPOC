"use client";

import { useEffect, useState } from "react";
import { fetchAudits } from "@/entities/audit/api/audit-api";
import { ReviewAudit } from "@/entities/audit/model/types";
import { Card } from "@/shared/ui/card";

export function AuditPage() {
  const [audits, setAudits] = useState<ReviewAudit[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    fetchAudits(100)
      .then(setAudits)
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  }, []);

  return (
    <main style={{ maxWidth: 1200, margin: "0 auto", padding: 20, display: "grid", gap: 16 }}>
      <header style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12 }}>
        <div>
          <h1 style={{ marginBottom: 6 }}>Execution Audit Log</h1>
          <p style={{ margin: 0, color: "var(--muted)" }}>
            History of all AI code reviews processed by Langflow.
          </p>
        </div>
        <a href="/dashboard" style={{ textDecoration: "none" }}>
          <button style={{ padding: "8px 16px", borderRadius: 6, border: "none", cursor: "pointer" }}>
            &larr; Back to Dashboard
          </button>
        </a>
      </header>

      {error && <p style={{ color: "red" }}>{error}</p>}

      <Card title="Recent Executions">
        {loading ? (
          <p>Loading records...</p>
        ) : audits.length === 0 ? (
          <p>No audits recorded yet.</p>
        ) : (
          <div style={{ overflowX: "auto" }}>
            <table style={{ width: "100%", borderCollapse: "collapse", textAlign: "left" }}>
              <thead>
                <tr style={{ borderBottom: "1px solid var(--border)", padding: "12px 0" }}>
                  <th style={{ padding: 12 }}>Timestamp</th>
                  <th style={{ padding: 12 }}>Project</th>
                  <th style={{ padding: 12 }}>Commit</th>
                  <th style={{ padding: 12 }}>Files/Commits</th>
                  <th style={{ padding: 12 }}>Duration</th>
                  <th style={{ padding: 12 }}>Result</th>
                </tr>
              </thead>
              <tbody>
                {audits.map((audit) => (
                  <tr key={audit.id} style={{ borderBottom: "1px solid var(--border)" }}>
                    <td style={{ padding: 12, whiteSpace: "nowrap" }}>
                      {new Date(audit.timestamp).toLocaleString()}
                    </td>
                    <td style={{ padding: 12, fontWeight: 500 }}>{audit.projectName}</td>
                    <td style={{ padding: 12 }}>
                      <code style={{ background: "var(--layer-2)", padding: "2px 6px", borderRadius: 4 }}>
                        {audit.commitSha.substring(0, 8)}
                      </code>
                    </td>
                    <td style={{ padding: 12 }}>{audit.commitCount}</td>
                    <td style={{ padding: 12 }}>{(audit.durationMilliseconds / 1000).toFixed(1)}s</td>
                    <td style={{ padding: 12 }}>
                      {audit.success ? (
                        <span style={{ color: "green", fontWeight: 500 }}>Success</span>
                      ) : (
                        <span style={{ color: "red", fontWeight: 500 }} title={audit.errorMessage}>
                          Failed
                        </span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>
    </main>
  );
}
