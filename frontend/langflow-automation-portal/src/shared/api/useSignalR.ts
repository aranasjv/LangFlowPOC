"use client";

import { useEffect, useState } from "react";
import * as signalR from "@microsoft/signalr";

export function useSignalR(hubUrl: string) {
  const [connection, setConnection] = useState<signalR.HubConnection | null>(null);

  useEffect(() => {
    const connect = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl)
      .withAutomaticReconnect()
      .build();

    setConnection(connect);

    connect.start()
      .then(() => console.log("Connected to SignalR Hub at", hubUrl))
      .catch((err) => console.error("SignalR Connection Error: ", err));

    return () => {
      connect.stop();
    };
  }, [hubUrl]);

  return connection;
}
