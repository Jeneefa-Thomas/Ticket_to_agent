import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { PROJECT_STATUS_LABELS, TRADE_LABELS, budgetUsedPercent, isOverBudgetPace, money } from '../../core/format';
import { Dashboard, Project } from '../../core/models';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink],
  templateUrl: './dashboard.html',
})
export class DashboardPage implements OnInit {
  private readonly api = inject(ApiService);

  protected readonly summary = signal<Dashboard | null>(null);
  protected readonly projects = signal<Project[]>([]);
  protected readonly error = signal<string | null>(null);

  protected readonly money = money;
  protected readonly statusLabel = PROJECT_STATUS_LABELS;
  protected readonly tradeLabel = TRADE_LABELS;
  protected readonly budgetUsed = budgetUsedPercent;
  protected readonly overPace = isOverBudgetPace;

  protected readonly today = new Date();

  /** Projects still on site (not completed), for the cards. */
  protected readonly liveProjects = computed(() => this.projects().filter(p => p.status !== 'Completed'));

  protected readonly portfolioUsed = computed(() => {
    const s = this.summary();
    return s ? budgetUsedPercent({ budget: s.totalBudget, spent: s.totalSpent }) : 0;
  });

  /** Largest open-issue count by trade, for scaling the bars. */
  protected readonly maxTradeCount = computed(() => Math.max(1, ...(this.summary()?.openIssuesByTrade.map(t => t.open) ?? [])));

  ngOnInit(): void {
    forkJoin({ summary: this.api.dashboard(), projects: this.api.projects() }).subscribe({
      next: ({ summary, projects }) => {
        this.summary.set(summary);
        this.projects.set(projects);
      },
      error: () => this.error.set('Could not load the dashboard. Is the API running on http://localhost:5080?'),
    });
  }
}
