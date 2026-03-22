import { create } from "zustand";
import { persist } from "zustand/middleware";

export interface AppSettings {
  userApiKey: string;
  chatFlowId: string;
  theme: "light" | "dark" | "system";
  setApiKey: (key: string) => void;
  setChatFlowId: (id: string) => void;
  setTheme: (theme: "light" | "dark" | "system") => void;
}

export const useSettingsStore = create<AppSettings>()(
  persist(
    (set) => ({
      userApiKey: "",
      chatFlowId: "",
      theme: "system",
      setApiKey: (key) => set({ userApiKey: key }),
      setChatFlowId: (id) => set({ chatFlowId: id }),
      setTheme: (theme) => set({ theme })
    }),
    {
      name: "langflow-automation-settings"
    }
  )
);
