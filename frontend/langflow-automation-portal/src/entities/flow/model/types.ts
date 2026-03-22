export type FlowSummary = {
  id: string;
  name: string;
  description?: string | null;
  updatedAt?: string | null;
  folderId?: string | null;
  isExample: boolean;
};

export type FlowOperationResult = {
  success: boolean;
  message: string;
  flow?: FlowSummary | null;
};
