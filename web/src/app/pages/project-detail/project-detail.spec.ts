import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Issue, Project } from '../../core/models';
import { ProjectDetailPage } from './project-detail';

const API = 'http://localhost:5080/api';

const project: Project = {
  id: 7,
  code: 'PRJ-1007',
  name: 'Westgate Office Tower',
  client: 'Westgate Holdings',
  location: 'Austin, TX',
  manager: 'Marcus Lee',
  status: 'Active',
  startDate: '2026-04-01',
  targetCompletion: '2028-04-01',
  budget: 72_000_000,
  spent: 25_400_000,
  progressPercent: 38,
  openIssues: 1,
  criticalIssues: 1,
};

const issue: Issue = {
  id: 3,
  projectId: 7,
  title: 'Steel beam connection bolts not torqued',
  location: 'Level 9 · Grid F7',
  trade: 'Steel',
  priority: 'Critical',
  status: 'Open',
  createdAt: '2026-12-01T10:00:00Z',
  resolvedAt: null,
  dueDate: null,
};

/** Local ISO date (yyyy-MM-dd) `offsetDays` from today. */
function isoDay(offsetDays: number): string {
  const d = new Date();
  d.setDate(d.getDate() + offsetDays);
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

describe('ProjectDetailPage', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProjectDetailPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(issues: Issue[] = [issue]) {
    const fixture = TestBed.createComponent(ProjectDetailPage);
    fixture.componentRef.setInput('id', 7);
    fixture.detectChanges();
    http.expectOne(`${API}/projects/7`).flush(project);
    http.expectOne(`${API}/projects/7/issues`).flush(issues);
    await fixture.whenStable();
    return fixture;
  }

  it('shows the project header and its punch list', async () => {
    const el = (await render()).nativeElement as HTMLElement;

    expect(el.querySelector('h1')?.textContent).toContain('Westgate Office Tower');
    expect(el.querySelector('.issue-title')?.textContent).toContain('Steel beam connection bolts not torqued');
    expect(el.textContent).toContain('1 critical');
  });

  it('raises a new issue and puts it at the top of the list', async () => {
    const fixture = await render();
    const el = fixture.nativeElement as HTMLElement;

    const title = el.querySelector<HTMLInputElement>('input[formControlName="title"]')!;
    const location = el.querySelector<HTMLInputElement>('input[formControlName="location"]')!;
    title.value = 'Exposed rebar at stair landing';
    title.dispatchEvent(new Event('input'));
    location.value = 'Stair 2 · Level 5';
    location.dispatchEvent(new Event('input'));
    el.querySelector<HTMLFormElement>('.issue-form')!.dispatchEvent(new Event('submit'));

    const req = http.expectOne(`${API}/projects/7/issues`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({
      title: 'Exposed rebar at stair landing',
      location: 'Stair 2 · Level 5',
      trade: 'General',
      priority: 'Medium',
      dueDate: null,
    });
    req.flush({ ...issue, id: 9, title: 'Exposed rebar at stair landing', priority: 'Medium', trade: 'General' });
    await fixture.whenStable();

    const titles = [...el.querySelectorAll('.issue-title')].map(e => e.textContent?.trim());
    expect(titles).toEqual(['Exposed rebar at stair landing', 'Steel beam connection bolts not torqued']);
  });

  it('AC1: sends the chosen due date when raising an issue', async () => {
    const fixture = await render();
    const el = fixture.nativeElement as HTMLElement;
    const due = isoDay(5);

    const title = el.querySelector<HTMLInputElement>('input[formControlName="title"]')!;
    const location = el.querySelector<HTMLInputElement>('input[formControlName="location"]')!;
    const dueDate = el.querySelector<HTMLInputElement>('input[formControlName="dueDate"]')!;
    title.value = 'Missing fire caulk';
    title.dispatchEvent(new Event('input'));
    location.value = 'Level 2';
    location.dispatchEvent(new Event('input'));
    dueDate.value = due;
    dueDate.dispatchEvent(new Event('input'));
    el.querySelector<HTMLFormElement>('.issue-form')!.dispatchEvent(new Event('submit'));

    const req = http.expectOne(`${API}/projects/7/issues`);
    expect(req.request.body.dueDate).toBe(due);
    req.flush({ ...issue, id: 10, title: 'Missing fire caulk', dueDate: due });
    await fixture.whenStable();

    expect(el.textContent).toContain('Missing fire caulk');
  });

  it('AC1: keeps the due date when the status changes', async () => {
    const due = isoDay(5);
    const fixture = await render([{ ...issue, dueDate: due }]);
    const select = (fixture.nativeElement as HTMLElement).querySelector<HTMLSelectElement>('.status-select')!;

    select.value = 'InProgress';
    select.dispatchEvent(new Event('change'));

    const req = http.expectOne(`${API}/issues/3`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.dueDate).toBe(due);
    req.flush({ ...issue, status: 'InProgress', dueDate: due });
  });

  it('AC3: highlights overdue open issues in red', async () => {
    const fixture = await render([{ ...issue, dueDate: isoDay(-2) }]);
    const row = (fixture.nativeElement as HTMLElement).querySelector('tbody tr')!;

    expect(row.classList).toContain('text-danger');
    expect(row.querySelector('.due')?.classList).toContain('text-danger');
    expect(row.querySelector('.due')?.textContent).toContain('overdue');
  });

  it('AC3: does not highlight resolved or future issues', async () => {
    const fixture = await render([
      { ...issue, id: 1, dueDate: isoDay(-2), status: 'Resolved', resolvedAt: '2026-12-02T10:00:00Z' },
      { ...issue, id: 2, dueDate: isoDay(3) },
      { ...issue, id: 4, dueDate: isoDay(0) },
      { ...issue, id: 5, dueDate: null },
    ]);
    const el = fixture.nativeElement as HTMLElement;
    const rows = el.querySelectorAll('tbody tr');

    expect(rows.length).toBe(4);
    expect(el.querySelectorAll('tbody tr.text-danger').length).toBe(0);
    expect(el.querySelectorAll('td.due.text-danger').length).toBe(0);
    expect(rows[0].querySelector('.due')?.textContent).toMatch(/\w{3} \d{1,2}, \d{4}/);
    expect(rows[3].querySelector('.due')?.textContent).toContain('—');
  });

  it('does not submit an issue without a title', async () => {
    const fixture = await render();
    (fixture.nativeElement as HTMLElement).querySelector<HTMLFormElement>('.issue-form')!.dispatchEvent(new Event('submit'));

    http.expectNone(`${API}/projects/7/issues`);
  });
});
