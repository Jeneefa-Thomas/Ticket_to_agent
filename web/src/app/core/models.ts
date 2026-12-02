export type ProjectStatus = 'Planning' | 'Active' | 'OnHold' | 'Completed';
export type IssueStatus = 'Open' | 'InProgress' | 'Resolved';
export type IssuePriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type Trade = 'General' | 'Concrete' | 'Steel' | 'Electrical' | 'Plumbing' | 'Hvac' | 'Finishes';

export const ISSUE_STATUSES: readonly IssueStatus[] = ['Open', 'InProgress', 'Resolved'];
export const ISSUE_PRIORITIES: readonly IssuePriority[] = ['Low', 'Medium', 'High', 'Critical'];
export const TRADES: readonly Trade[] = ['General', 'Concrete', 'Steel', 'Electrical', 'Plumbing', 'Hvac', 'Finishes'];

export interface Project {
  id: number;
  code: string;
  name: string;
  client: string;
  location: string;
  manager: string;
  status: ProjectStatus;
  /** ISO date, e.g. "2026-03-01". */
  startDate: string;
  /** ISO date, e.g. "2027-09-30". */
  targetCompletion: string;
  budget: number;
  spent: number;
  progressPercent: number;
  openIssues: number;
  criticalIssues: number;
}

export interface NewProject {
  name: string;
  client: string;
  location: string;
  manager: string;
  startDate: string;
  targetCompletion: string;
  budget: number;
}

export interface Issue {
  id: number;
  projectId: number;
  title: string;
  location: string;
  trade: Trade;
  priority: IssuePriority;
  status: IssueStatus;
  createdAt: string;
  resolvedAt: string | null;
  /** ISO date, e.g. "2026-12-15", or null when no due date was set. */
  dueDate: string | null;
}

export interface NewIssue {
  title: string;
  location: string;
  trade: Trade;
  priority: IssuePriority;
  /** ISO date; omit or null for no due date. Must not be in the past. */
  dueDate?: string | null;
}

export interface Dashboard {
  totalProjects: number;
  activeProjects: number;
  totalBudget: number;
  totalSpent: number;
  openIssues: number;
  criticalIssues: number;
  openIssuesByTrade: { trade: Trade; open: number }[];
}
