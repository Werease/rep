export type Report = {
  mode: string;
  score: number;
  confidence: string;
  coverage: string;
  date: string;
  commitSha?: string;
  facts: string[];
  strengths: string[];
  risks: string[];
  recommendations: string[];
  effort: string;
  valuation: { low?: number; high?: number; explanation: string };
  profitability: string;
  monetization: string[];
  ai?: {
    status?: "completed" | "partial" | "unavailable";
    provider?: string;
    model?: string;
    findings?: CodeFinding[];
    summaries?: string[];
    errors?: string[];
    completedBatches?: number;
    totalBatches?: number;
    reviewedFiles?: number;
    reviewedCharacters?: number;
    eligibleFiles?: number;
    excludedFiles?: number;
    truncatedFiles?: number;
    redactedLines?: number;
    reviewedPaths?: string[];
    reviewedRanges?: string[];
    snapshotSha256?: string;
    rejectedFindings?: number;
    summary?: string;
    recommendations?: string[];
    assumptions?: string[];
    error?: string;
  };
};

export type CodeFinding = {
  severity: "critical" | "high" | "medium" | "low" | "info";
  category: string;
  title: string;
  path: string;
  startLine: number;
  endLine: number;
  evidence: string;
  explanation: string;
  impact: string;
  recommendation: string;
  confidence: "high" | "medium" | "low";
  effort: string;
};

export type Audit = {
  id: string;
  projectId: string;
  status: string;
  createdAt: string;
  completedAt?: string;
  error?: string;
  result?: Report;
};
