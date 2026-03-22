"use client";

import { useState } from "react";
import { sendChatMessage } from "@/entities/chat/api/chat-api";
import { useSettingsStore } from "@/entities/settings/model/useSettingsStore";

export function ChatAssistant() {
  const [isOpen, setIsOpen] = useState(false);
  const [messages, setMessages] = useState<{ role: "user" | "bot"; content: string }[]>([]);
  const [input, setInput] = useState("");
  const [loading, setLoading] = useState(false);
  const [sessionId] = useState(() => crypto.randomUUID());

  async function handleSend() {
    if (!input.trim() || loading) return;

    const userMessage = input.trim();
    setMessages((prev) => [...prev, { role: "user", content: userMessage }]);
    setInput("");
    setLoading(true);

    try {
      const globalFlowId = useSettingsStore.getState().chatFlowId;
      const targetFlowId = globalFlowId ? globalFlowId : "default";

      const response = await sendChatMessage(userMessage, sessionId, targetFlowId);
      setMessages((prev) => [...prev, { role: "bot", content: response.message }]);
    } catch (error) {
      setMessages((prev) => [
        ...prev,
        { role: "bot", content: `Error: ${error instanceof Error ? error.message : "Failed to connect to backend."}` },
      ]);
    } finally {
      setLoading(false);
    }
  }

  return (
    <div style={{ position: "fixed", bottom: 20, right: 20, zIndex: 9999 }}>
      {isOpen && (
        <div
          style={{
            width: 320,
            height: 480,
            backgroundColor: "var(--layer-1)",
            border: "1px solid var(--border)",
            borderRadius: 12,
            boxShadow: "0 8px 32px rgba(0,0,0,0.2)",
            display: "flex",
            flexDirection: "column",
            overflow: "hidden",
            marginBottom: 12,
          }}
        >
          <header
            style={{
              padding: "12px 16px",
              backgroundColor: "var(--layer-2)",
              borderBottom: "1px solid var(--border)",
              display: "flex",
              justifyContent: "space-between",
              alignItems: "center",
            }}
          >
            <h3 style={{ margin: 0, fontSize: 16 }}>Langflow Assistant</h3>
            <button
              onClick={() => setIsOpen(false)}
              style={{ background: "transparent", border: "none", cursor: "pointer", fontSize: 16 }}
            >
              &times;
            </button>
          </header>

          <div style={{ flex: 1, overflowY: "auto", padding: 16, display: "flex", flexDirection: "column", gap: 12 }}>
            {messages.length === 0 && (
              <p style={{ color: "var(--muted)", textAlign: "center", fontSize: 14 }}>
                Ask a question about the automation runs or code reviews!
              </p>
            )}
            {messages.map((msg, i) => (
              <div
                key={i}
                style={{
                  alignSelf: msg.role === "user" ? "flex-end" : "flex-start",
                  backgroundColor: msg.role === "user" ? "var(--foreground)" : "var(--layer-2)",
                  color: msg.role === "user" ? "var(--background)" : "inherit",
                  padding: "8px 12px",
                  borderRadius: 12,
                  maxWidth: "85%",
                  wordWrap: "break-word",
                  fontSize: 14,
                }}
              >
                {msg.content}
              </div>
            ))}
            {loading && (
              <div style={{ alignSelf: "flex-start", color: "var(--muted)", fontSize: 14 }}>
                Typing...
              </div>
            )}
          </div>

          <div style={{ padding: 12, borderTop: "1px solid var(--border)" }}>
            <form
              onSubmit={(e) => {
                e.preventDefault();
                handleSend();
              }}
              style={{ display: "flex", gap: 8 }}
            >
              <input
                type="text"
                placeholder="Message..."
                value={input}
                onChange={(e) => setInput(e.target.value)}
                style={{
                  flex: 1,
                  padding: "8px 12px",
                  borderRadius: 6,
                  border: "1px solid var(--border)",
                  backgroundColor: "var(--background)",
                  color: "inherit",
                }}
              />
              <button
                type="submit"
                disabled={loading || !input.trim()}
                style={{ padding: "8px 16px", borderRadius: 6, border: "none", cursor: "pointer", fontWeight: 500 }}
              >
                Send
              </button>
            </form>
          </div>
        </div>
      )}

      <button
        onClick={() => setIsOpen(!isOpen)}
        style={{
          width: 56,
          height: 56,
          borderRadius: "50%",
          backgroundColor: isOpen ? "var(--layer-2)" : "var(--foreground)",
          color: isOpen ? "var(--foreground)" : "var(--background)",
          border: isOpen ? "1px solid var(--border)" : "none",
          boxShadow: "0 4px 12px rgba(0,0,0,0.15)",
          cursor: "pointer",
          display: "flex",
          justifyContent: "center",
          alignItems: "center",
          fontSize: 24,
          float: "right",
        }}
        title="Toggle Assistant"
      >
        {isOpen ? "&times;" : "💬"}
      </button>
    </div>
  );
}
