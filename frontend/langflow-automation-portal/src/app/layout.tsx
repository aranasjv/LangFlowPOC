import "./globals.css";
import type { Metadata } from "next";
import type { ReactNode } from "react";
import { ChatAssistant } from "@/widgets/chat-assistant/ui/chat-assistant";

export const metadata: Metadata = {
  title: "Langflow Automation Portal",
  description: "Base framework for Langflow-integrated team automation."
};

type RootLayoutProps = {
  children: ReactNode;
};

export default function RootLayout({ children }: RootLayoutProps) {
  return (
    <html lang="en">
      <body>
        {children}
        <ChatAssistant />
      </body>
    </html>
  );
}
