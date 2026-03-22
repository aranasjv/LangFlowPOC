import type { PropsWithChildren } from "react";

type CardProps = PropsWithChildren<{
  title?: string;
}>;

export function Card({ title, children }: CardProps) {
  return (
    <section
      style={{
        border: "1px solid var(--line)",
        background: "linear-gradient(180deg, var(--panel), var(--panel-alt))",
        borderRadius: 14,
        padding: 16
      }}
    >
      {title ? <h3 style={{ marginTop: 0 }}>{title}</h3> : null}
      {children}
    </section>
  );
}
