import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Dashboard, Project } from '../../core/models';
import { DashboardPage } from './dashboard';

const API = 'http://localhost:5080/api';

const project = (overrides: Partial<Project>): Project => ({
  id: 1,
  code: 'PRJ-1001',
  name: 'Harbor Point Medical Center',
  client: 'Harbor Point Health',
  location: 'Denver, CO',
  manager: 'Priya Raman',
  status: 'Active',
  startDate: '2025-10-01',
  targetCompletion: '2027-09-01',
  budget: 100,
  spent: 50,
  progressPercent: 50,
  openIssues: 2,
  criticalIssues: 1,
  ...overrides,
});

const summary: Dashboard = {
  totalProjects: 2,
  activeProjects: 1,
  totalBudget: 48_500_000,
  totalSpent: 29_100_000,
  openIssues: 3,
  criticalIssues: 1,
  openIssuesByTrade: [
    { trade: 'Hvac', open: 2 },
    { trade: 'Steel', open: 1 },
  ],
};

describe('DashboardPage', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DashboardPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(projects: Project[]): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(DashboardPage);
    fixture.detectChanges();
    http.expectOne(`${API}/dashboard`).flush(summary);
    http.expectOne(`${API}/projects`).flush(projects);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows the portfolio KPIs', async () => {
    const el = await render([project({})]);

    const values = [...el.querySelectorAll('.kpi-value')].map(e => e.textContent?.trim());
    expect(values).toEqual(['1', '$48.5M', '60%', '3']);
    expect(el.textContent).toContain('1 critical');
  });

  it('lists only projects still on site and the trade breakdown', async () => {
    const el = await render([project({}), project({ id: 2, name: 'Civic Library Renovation', status: 'Completed' })]);

    const names = [...el.querySelectorAll('.project-card h3')].map(e => e.textContent?.trim());
    expect(names).toEqual(['Harbor Point Medical Center']);
    const trades = [...el.querySelectorAll('.trade-name')].map(e => e.textContent?.trim());
    expect(trades).toEqual(['HVAC', 'Structural steel']);
  });

  it('shows an error when the API is unreachable', async () => {
    const fixture = TestBed.createComponent(DashboardPage);
    fixture.detectChanges();
    http.expectOne(`${API}/dashboard`).error(new ProgressEvent('error'));
    http.match(`${API}/projects`);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('.alert')?.textContent).toContain('Could not load');
  });
});
