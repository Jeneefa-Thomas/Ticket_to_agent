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

/** Local ISO date (yyyy-mm-dd), `offsetDays` from today. */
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

    const set = (selector: string, value: string) => {
      const input = el.querySelector<HTMLInputElement>(selector)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    set('input[formControlName="title"]', 'Missing cover plate');
    set('input[formControlName="location"]', 'Level 1');
    set('input[formControlName="dueDate"]', due);
    el.querySelector<HTMLFormElement>('.issue-form')!.dispatchEvent(new Event('submit'));

    const req = http.expectOne(`${API}/projects/7/issues`);
    expect(req.request.body.dueDate).toBe(due);
    req.flush({ ...issue, id: 10, title: 'Missing cover plate', dueDate: due });
    await fixture.whenStable();

    expect(el.textContent).toContain('Missing cover plate');
  });

  it('AC1: keeps the due date when changing an issue status', async () => {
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

  it('AC2: shows the server message when the due date is rejected', async () => {
    const fixture = await render();
    const el = fixture.nativeElement as HTMLElement;

    const set = (selector: string, value: string) => {
      const input = el.querySelector<HTMLInputElement>(selector)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    set('input[formControlName="title"]', 'Late already');
    set('input[formControlName="location"]', 'Roof');
    set('input[formControlName="dueDate"]', isoDay(-1));
    el.querySelector<HTMLFormElement>('.issue-form')!.dispatchEvent(new Event('submit'));

    http
      .expectOne(`${API}/projects/7/issues`)
      .flush({ errors: { DueDate: ['The due date cannot be in the past.'] } }, { status: 400, statusText: 'Bad Request' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(el.querySelector('.alert')?.textContent).toContain('The due date cannot be in the past.');
  });

  it('AC3: shows the due date column', async () => {
    const el = (await render([{ ...issue, dueDate: isoDay(5) }])).nativeElement as HTMLElement;

    const headers = [...el.querySelectorAll('th')].map(h => h.textContent?.trim());
    expect(headers).toContain('Due');
  });

  it('AC3: highlights overdue open issues in red', async () => {
    const el = (await render([{ ...issue, dueDate: isoDay(-2) }])).nativeElement as HTMLElement;

    const dueCell = el.querySelector('tbody tr td.text-danger');
    expect(dueCell).not.toBeNull();
    expect(dueCell?.textContent).toContain('overdue');
  });

  it('AC3: does not highlight resolved or future issues', async () => {
    const el = (
      await render([
        { ...issue, id: 1, status: 'Resolved', dueDate: isoDay(-2), resolvedAt: '2026-12-01T10:00:00Z' },
        { ...issue, id: 2, dueDate: isoDay(3) },
        { ...issue, id: 4, dueDate: isoDay(0) },
        { ...issue, id: 5, dueDate: null },
      ])
    ).nativeElement as HTMLElement;

    expect(el.querySelectorAll('tbody tr').length).toBe(4);
    expect(el.querySelector('tbody td.text-danger')).toBeNull();
  });

  it('does not submit an issue without a title', async () => {
    const fixture = await render();
    (fixture.nativeElement as HTMLElement).querySelector<HTMLFormElement>('.issue-form')!.dispatchEvent(new Event('submit'));

    http.expectNone(`${API}/projects/7/issues`);
  });
});
