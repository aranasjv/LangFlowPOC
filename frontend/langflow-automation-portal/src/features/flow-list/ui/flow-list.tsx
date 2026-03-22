"use client";

import type { FlowSummary } from "@/entities/flow/model/types";
import { Button } from "@/shared/ui/button";
import { Card } from "@/shared/ui/card";

type FlowListProps = {
  flows: FlowSummary[];
  onClone: (flow: FlowSummary) => Promise<void>;
  onOpen: (flowId: string) => void;
};

export function FlowList({ flows, onClone, onOpen }: FlowListProps) {
  if (flows.length === 0) {
    return <p style={{ color: "var(--muted)" }}>No flows loaded yet.</p>;
  }

  return (
    <div
      style={{
        display: "grid",
        gridTemplateColumns: "repeat(auto-fill, minmax(280px, 1fr))",
        gap: 12
      }}
    >
      {flows.map((flow) => (
        <Card key={flow.id} title={flow.name}>
          <p style={{ color: "var(--muted)", minHeight: 40 }}>
            {flow.description ?? "No description"}
          </p>
          {flow.isExample ? (
            <p style={{ color: "#fbbf24", fontSize: 12, marginTop: 0 }}>
              Built-in example. Clone is disabled because these templates can break connections.
            </p>
          ) : null}
          <p style={{ color: "var(--muted)", fontSize: 12, wordBreak: "break-all" }}>{flow.id}</p>
          <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
            <Button onClick={() => onClone(flow)} disabled={flow.isExample}>
              Create from Template
            </Button>
            <Button variant="ghost" onClick={() => onOpen(flow.id)}>
              Open
            </Button>
          </div>
        </Card>
      ))}
    </div>
  );
}
