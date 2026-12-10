import type { Project } from "../projects/types";

export type Result = {
  items: Project[];
  total: number;
  page: number;
  pageSize: number;
  typoFallback?: boolean;
  stats: { projects: number; developers: number; audited: number };
};
