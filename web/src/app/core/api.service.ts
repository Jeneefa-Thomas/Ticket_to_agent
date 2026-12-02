import { HttpClient } from '@angular/common/http';
import { Injectable, InjectionToken, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Dashboard, Issue, IssueStatus, NewIssue, NewProject, Project } from './models';

/** Base URL of the SiteTrack API (it allows CORS from http://localhost:4200 in Development). */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => 'http://localhost:5080',
});

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = `${inject(API_BASE_URL)}/api`;

  dashboard(): Observable<Dashboard> {
    return this.http.get<Dashboard>(`${this.base}/dashboard`);
  }

  projects(): Observable<Project[]> {
    return this.http.get<Project[]>(`${this.base}/projects`);
  }

  project(id: number): Observable<Project> {
    return this.http.get<Project>(`${this.base}/projects/${id}`);
  }

  createProject(project: NewProject): Observable<Project> {
    return this.http.post<Project>(`${this.base}/projects`, project);
  }

  issues(projectId: number): Observable<Issue[]> {
    return this.http.get<Issue[]>(`${this.base}/projects/${projectId}/issues`);
  }

  createIssue(projectId: number, issue: NewIssue): Observable<Issue> {
    return this.http.post<Issue>(`${this.base}/projects/${projectId}/issues`, issue);
  }

  setIssueStatus(issue: Issue, status: IssueStatus): Observable<Issue> {
    const { title, location, trade, priority, dueDate } = issue;
    return this.http.put<Issue>(`${this.base}/issues/${issue.id}`, { title, location, trade, priority, status, dueDate });
  }

  deleteIssue(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/issues/${id}`);
  }
}
