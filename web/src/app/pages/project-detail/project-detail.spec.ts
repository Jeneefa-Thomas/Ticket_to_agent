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
    });
    req.flush({ ...issue, id: 9, title: 'Exposed rebar at stair landing', priority: 'Medium', trade: 'General' });
    await fixture.whenStable();

    const titles = [...el.querySelectorAll('.issue-title')].map(e => e.textContent?.trim());
    expect(titles).toEqual(['Exposed rebar at stair landing', 'Steel beam connection bolts not torqued']);
  });

  it('AC3: shows the due date in the punch list', async () => {
    const el = (await render([{ ...issue, dueDate: '2099-03-15' }])).nativeElement as HTMLElement;

    expect(el.querySelector('.issue-due')?.textContent).toContain('Mar 15');
  });

  it('AC3: highlights overdue open issues in red', async () => {
    const el = (await render([{ ...issue, dueDate: '2020-01-01' }])).nativeElement as HTMLElement;

    const due = el.querySelector('.issue-due')!;
    expect(due.classList).toContain('text-danger');
    expect(due.textContent).toContain('Jan 1');
  });

  it('AC3: does not highlight issues that are not yet due', async () => {
    const el = (await render([{ ...issue, dueDate: '2099-03-15' }])).nativeElement as HTMLElement;

    expect(el.querySelector('.issue-due')!.classList).not.toContain('text-danger');
  });

  it('AC3: does not highlight overdue issues that are resolved', async () => {
    const el = (await render([{ ...issue, status: 'Resolved', dueDate: '2020-01-01' }])).nativeElement as HTMLElement;

    expect(el.querySelector('.issue-due')!.classList).not.toContain('text-danger');
  });

  it('AC1: sends the chosen due date when raising an issue', async () => {
    const fixture = await render();
    const el = fixture.nativeElement as HTMLElement;

    const fill = (selector: string, value: string) => {
      const input = el.querySelector<HTMLInputElement>(selector)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    fill('input[formControlName="title"]', 'Loose handrail');
    fill('input[formControlName="location"]', 'Stair 1');
    fill('input[formControlName="dueDate"]', '2099-05-01');
    el.querySelector<HTMLFormElement>('.issue-form')!.dispatchEvent(new Event('submit'));

    const req = http.expectOne(`${API}/projects/7/issues`);
    expect(req.request.body).toEqual({
      title: 'Loose handrail',
      location: 'Stair 1',
      trade: 'General',
      priority: 'Medium',
      dueDate: '2099-05-01',
    });
    req.flush({ ...issue, id: 10, title: 'Loose handrail', dueDate: '2099-05-01' });
    await fixture.whenStable();
  });

  it('AC1: keeps the due date when the status changes', async () => {
    const fixture = await render([{ ...issue, dueDate: '2099-03-15' }]);
    const el = fixture.nativeElement as HTMLElement;

    const select = el.querySelector<HTMLSelectElement>('.status-select')!;
    select.value = 'Resolved';
    select.dispatchEvent(new Event('change'));

    const req = http.expectOne(`${API}/issues/3`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.dueDate).toBe('2099-03-15');
    req.flush({ ...issue, status: 'Resolved', dueDate: '2099-03-15' });
    await fixture.whenStable();
  });

  it('does not submit an issue without a title', async () => {
    const fixture = await render();
    (fixture.nativeElement as HTMLElement).querySelector<HTMLFormElement>('.issue-form')!.dispatchEvent(new Event('submit'));

    http.expectNone(`${API}/projects/7/issues`);
  });
});
