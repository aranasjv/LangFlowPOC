"use client";

import { useState } from "react";
import { Button } from "@/shared/ui/button";
import { apiFetch } from "@/shared/api/http";

type DailyJobTriggerProps = {
  onDone?: (message: string) => void;
};

type DailyJobResponse = {
  status: string;
  jobId: string;
};

export function DailyJobTrigger({ onDone }: DailyJobTriggerProps) {
  const [loading, setLoading] = useState(false);

  return (
    <Button
      disabled={loading}
      onClick={async () => {
        setLoading(true);
        try {
          const response = await apiFetch<DailyJobResponse>("/api/automation/jobs/daily/run-now", {
            method: "POST"
          });
          onDone?.(`Job queued: ${response.jobId}`);
        } catch (error) {
          onDone?.(error instanceof Error ? error.message : "Failed to queue job.");
        } finally {
          setLoading(false);
        }
      }}
    >
      {loading ? "Queueing..." : "Queue Daily Job"}
    </Button>
  );
}
