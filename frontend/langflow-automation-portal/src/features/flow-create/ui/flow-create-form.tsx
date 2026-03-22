"use client";

import { useState } from "react";
import { Button } from "@/shared/ui/button";
import { TextArea, TextInput } from "@/shared/ui/input";

type FlowCreateFormProps = {
  onSubmit: (input: { name: string; description?: string }) => Promise<void>;
};

export function FlowCreateForm({ onSubmit }: FlowCreateFormProps) {
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");

  return (
    <form
      onSubmit={async (event) => {
        event.preventDefault();
        if (!name.trim()) {
          return;
        }

        await onSubmit({
          name: name.trim(),
          description: description.trim() || undefined
        });
        setName("");
        setDescription("");
      }}
      style={{ display: "grid", gap: 10 }}
    >
      <TextInput
        placeholder="Flow name"
        value={name}
        onChange={(event) => setName(event.target.value)}
      />
      <TextArea
        rows={4}
        placeholder="Description (optional)"
        value={description}
        onChange={(event) => setDescription(event.target.value)}
      />
      <Button variant="primary" type="submit">
        Create Flow
      </Button>
    </form>
  );
}
