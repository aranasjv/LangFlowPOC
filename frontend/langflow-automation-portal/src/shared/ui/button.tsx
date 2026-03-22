import type { ButtonHTMLAttributes, PropsWithChildren } from "react";

type Variant = "primary" | "secondary" | "ghost";

type ButtonProps = PropsWithChildren<
  ButtonHTMLAttributes<HTMLButtonElement> & {
    variant?: Variant;
  }
>;

export function Button({ children, variant = "secondary", ...rest }: ButtonProps) {
  const background =
    variant === "primary" ? "var(--green)" : variant === "ghost" ? "transparent" : "var(--blue)";
  const border = variant === "ghost" ? "1px solid var(--line)" : "none";
  const disabled = Boolean(rest.disabled);

  return (
    <button
      {...rest}
      style={{
        padding: "10px 14px",
        borderRadius: 10,
        border,
        background,
        color: "white",
        cursor: disabled ? "not-allowed" : "pointer",
        fontWeight: 600,
        opacity: disabled ? 0.55 : 1
      }}
    >
      {children}
    </button>
  );
}
