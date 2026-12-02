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

  async function render() {
    const fixture = TestBed.createComponent(ProjectDetailPage);
    fixture.componentRef.setInput('id', 7);
    fixture.detectChanges();
    http.expectOne(`${API}/projects/7`).flush(project);
    http.expectOne(`${API}/projects/7/issues`).flush([issue]);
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

  it('does not submit an issue without a title', async () => {
    const fixture = await render();
    (fixture.nativeElement as HTMLElement).querySelector<HTMLFormElement>('.issue-form')!.dispatchEvent(new Event('submit'));

    http.expectNone(`${API}/projects/7/issues`);
  });
});
