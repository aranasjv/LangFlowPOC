import type { InputHTMLAttributes, TextareaHTMLAttributes } from "react";

export function TextInput(props: InputHTMLAttributes<HTMLInputElement>) {
  return (
    <input
      {...props}
      style={{
        width: "100%",
        borderRadius: 10,
        border: "1px solid var(--line)",
        background: "#162948",
        color: "var(--text)",
        padding: "10px 12px",
        ...props.style
      }}
    />
  );
}

export function TextArea(props: TextareaHTMLAttributes<HTMLTextAreaElement>) {
  return (
    <textarea
      {...props}
      style={{
        width: "100%",
        borderRadius: 10,
        border: "1px solid var(--line)",
        background: "#162948",
        color: "var(--text)",
        padding: "10px 12px",
        ...props.style
      }}
    />
  );
}
