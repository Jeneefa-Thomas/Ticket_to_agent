import { Routes } from '@angular/router';
import { DashboardPage } from './pages/dashboard/dashboard';
import { ProjectDetailPage } from './pages/project-detail/project-detail';
import { ProjectsPage } from './pages/projects/projects';

export const routes: Routes = [
  { path: '', component: DashboardPage, title: 'Dashboard · SiteTrack' },
  { path: 'projects', component: ProjectsPage, title: 'Projects · SiteTrack' },
  { path: 'projects/:id', component: ProjectDetailPage, title: 'Project · SiteTrack' },
  { path: '**', redirectTo: '' },
];
