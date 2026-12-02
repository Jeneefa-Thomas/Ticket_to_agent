import { Issue, IssuePriority, IssueStatus, Project, ProjectStatus, Trade } from './models';

const compactUsd = new Intl.NumberFormat('en-US', {
  style: 'currency',
  currency: 'USD',
  notation: 'compact',
  // Both bounds explicit: currency defaults to 2 minimum decimals, and Node versions disagree on how
  // that combines with compact notation ("$950K" vs "$950.0K").
  minimumFractionDigits: 0,
  maximumFractionDigits: 1,
});

/** $48.5M, $950K … */
export function money(value: number): string {
  return compactUsd.format(value);
}

export const PROJECT_STATUS_LABELS: Record<ProjectStatus, string> = {
  Planning: 'Planning',
  Active: 'Active',
  OnHold: 'On hold',
  Completed: 'Completed',
};

export const ISSUE_STATUS_LABELS: Record<IssueStatus, string> = {
  Open: 'Open',
  InProgress: 'In progress',
  Resolved: 'Resolved',
};

export const PRIORITY_LABELS: Record<IssuePriority, string> = {
  Low: 'Low',
  Medium: 'Medium',
  High: 'High',
  Critical: 'Critical',
};

export const TRADE_LABELS: Record<Trade, string> = {
  General: 'General',
  Concrete: 'Concrete',
  Steel: 'Structural steel',
  Electrical: 'Electrical',
  Plumbing: 'Plumbing',
  Hvac: 'HVAC',
  Finishes: 'Finishes',
};

/** Share of the budget spent so far, 0–100+ (rounded). */
export function budgetUsedPercent(project: Pick<Project, 'budget' | 'spent'>): number {
  return project.budget > 0 ? Math.round((project.spent / project.budget) * 100) : 0;
}

/**
 * True when cost is running well ahead of physical progress
 * (more than 10 points of budget used beyond the work completed).
 */
export function isOverBudgetPace(project: Pick<Project, 'budget' | 'spent' | 'progressPercent' | 'status'>): boolean {
  return project.status !== 'Completed' && budgetUsedPercent(project) - project.progressPercent > 10;
}

/** Whole days from today (local) until an ISO date; negative when the date has passed. */
export function daysUntil(isoDate: string, today: Date = new Date()): number {
  const [y, m, d] = isoDate.split('-').map(Number);
  const target = Date.UTC(y, m - 1, d);
  const start = Date.UTC(today.getFullYear(), today.getMonth(), today.getDate());
  return Math.round((target - start) / 86_400_000);
}

/** True when an issue is not resolved and its due date is before today. Issues without a due date are never overdue. */
export function isOverdue(issue: Pick<Issue, 'status' | 'dueDate'>, today: Date = new Date()): boolean {
  return issue.status !== 'Resolved' && issue.dueDate !== null && daysUntil(issue.dueDate, today) < 0;
}
