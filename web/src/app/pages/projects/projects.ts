import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { PROJECT_STATUS_LABELS, budgetUsedPercent, isOverBudgetPace, money } from '../../core/format';
import { Project } from '../../core/models';

@Component({
  selector: 'app-projects',
  imports: [RouterLink, ReactiveFormsModule],
  templateUrl: './projects.html',
})
export class ProjectsPage implements OnInit {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  protected readonly projects = signal<Project[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly showForm = signal(false);
  protected readonly saving = signal(false);

  protected readonly money = money;
  protected readonly statusLabel = PROJECT_STATUS_LABELS;
  protected readonly budgetUsed = budgetUsedPercent;
  protected readonly overPace = isOverBudgetPace;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(120)]],
    client: ['', [Validators.required, Validators.maxLength(100)]],
    location: ['', [Validators.required, Validators.maxLength(100)]],
    manager: ['', [Validators.required, Validators.maxLength(100)]],
    startDate: ['', Validators.required],
    targetCompletion: ['', Validators.required],
    budget: [0, [Validators.required, Validators.min(0)]],
  });

  ngOnInit(): void {
    this.api.projects().subscribe({
      next: projects => {
        this.projects.set(projects);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load projects. Is the API running on http://localhost:5080?');
        this.loading.set(false);
      },
    });
  }

  protected create(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    if (value.targetCompletion < value.startDate) {
      this.error.set('Target completion must be on or after the start date.');
      return;
    }
    this.saving.set(true);
    this.api.createProject(value).subscribe({
      next: project => void this.router.navigate(['/projects', project.id]),
      error: () => {
        this.error.set('Could not create the project. Check the fields and try again.');
        this.saving.set(false);
      },
    });
  }
}
