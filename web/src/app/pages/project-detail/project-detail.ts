import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import {
  ISSUE_STATUS_LABELS,
  PRIORITY_LABELS,
  PROJECT_STATUS_LABELS,
  TRADE_LABELS,
  budgetUsedPercent,
  daysUntil,
  isOverBudgetPace,
  isOverdue,
  money,
} from '../../core/format';
import { ISSUE_PRIORITIES, ISSUE_STATUSES, Issue, IssuePriority, IssueStatus, Project, TRADES, Trade } from '../../core/models';

@Component({
  selector: 'app-project-detail',
  imports: [RouterLink, ReactiveFormsModule, DatePipe],
  templateUrl: './project-detail.html',
})
export class ProjectDetailPage implements OnInit {
  private readonly api = inject(ApiService);

  /** Route parameter `:id`, bound by the router. */
  readonly id = input.required({ transform: numberAttribute });

  protected readonly project = signal<Project | null>(null);
  protected readonly issues = signal<Issue[]>([]);
  protected readonly error = signal<string | null>(null);

  protected readonly trades = TRADES;
  protected readonly priorities = ISSUE_PRIORITIES;
  protected readonly statuses = ISSUE_STATUSES;
  protected readonly money = money;
  protected readonly isOverdue = isOverdue;
  protected readonly projectStatusLabel = PROJECT_STATUS_LABELS;
  protected readonly statusLabel = ISSUE_STATUS_LABELS;
  protected readonly priorityLabel = PRIORITY_LABELS;
  protected readonly tradeLabel = TRADE_LABELS;

  protected readonly openCount = computed(() => this.issues().filter(i => i.status !== 'Resolved').length);
  protected readonly criticalCount = computed(
    () => this.issues().filter(i => i.status !== 'Resolved' && i.priority === 'Critical').length,
  );
  protected readonly budgetUsed = computed(() => (this.project() ? budgetUsedPercent(this.project()!) : 0));
  protected readonly overPace = computed(() => (this.project() ? isOverBudgetPace(this.project()!) : false));
  protected readonly daysLeft = computed(() => (this.project() ? daysUntil(this.project()!.targetCompletion) : 0));

  protected readonly issueForm = inject(FormBuilder).nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    location: ['', [Validators.required, Validators.maxLength(100)]],
    trade: ['General' as Trade],
    priority: ['Medium' as IssuePriority],
    dueDate: [''],
  });

  ngOnInit(): void {
    const fail = () => this.error.set('Could not load this project. Is the API running on http://localhost:5080?');
    this.api.project(this.id()).subscribe({ next: p => this.project.set(p), error: fail });
    this.api.issues(this.id()).subscribe({ next: list => this.issues.set(list), error: fail });
  }

  protected addIssue(): void {
    if (this.issueForm.invalid) {
      this.issueForm.markAllAsTouched();
      return;
    }
    const { dueDate, ...rest } = this.issueForm.getRawValue();
    this.api.createIssue(this.id(), { ...rest, dueDate: dueDate || null }).subscribe({
      next: issue => {
        this.issues.update(list => [issue, ...list]);
        this.issueForm.reset();
        this.error.set(null);
      },
      error: (err: HttpErrorResponse) =>
        this.error.set(err.error?.errors?.DueDate?.[0] ?? 'Could not raise the issue.'),
    });
  }

  protected changeStatus(issue: Issue, status: string): void {
    this.api.setIssueStatus(issue, status as IssueStatus).subscribe({
      next: updated => this.issues.update(list => list.map(i => (i.id === updated.id ? updated : i))),
      error: () => this.error.set('Could not update the issue.'),
    });
  }

  protected remove(issue: Issue): void {
    this.api.deleteIssue(issue.id).subscribe({
      next: () => this.issues.update(list => list.filter(i => i.id !== issue.id)),
      error: () => this.error.set('Could not delete the issue.'),
    });
  }
}
