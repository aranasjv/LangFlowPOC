export interface ReviewAudit {
  id: string;
  timestamp: string;
  projectName: string;
  commitSha: string;
  commitCount: number;
  success: boolean;
  errorMessage?: string;
  durationMilliseconds: number;
}
