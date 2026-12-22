import { Routes } from '@angular/router';
import { noOpenDialog, signedIn, signedOut } from './core/guards';
import { Role } from './core/models';
import { texts } from './core/texts';

const title = (name: string) => `${name} | ${texts.app.name}`;
const lab: { role: Role } = { role: 'LabTechnician' };

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [signedOut],
    title: title(texts.login.title),
    loadComponent: () => import('./pages/login').then((m) => m.Login),
  },
  {
    path: '',
    canActivate: [signedIn],
    canActivateChild: [signedIn],
    loadComponent: () => import('./shell/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'overview' },
      {
        path: 'overview',
        title: title(texts.overview.title),
        canDeactivate: [noOpenDialog],
        loadComponent: () => import('./pages/overview').then((m) => m.Overview),
      },
      {
        path: 'requests',
        title: title(texts.requests.title),
        canDeactivate: [noOpenDialog],
        loadComponent: () => import('./pages/requests').then((m) => m.Requests),
      },
      {
        path: 'requests/:id',
        title: title(texts.requests.title),
        canDeactivate: [noOpenDialog],
        loadComponent: () => import('./pages/request-detail').then((m) => m.RequestDetail),
      },
      {
        path: 'units',
        data: lab,
        title: title(texts.units.title),
        canDeactivate: [noOpenDialog],
        loadComponent: () => import('./pages/units').then((m) => m.Units),
      },
      {
        path: 'units/:id',
        data: lab,
        title: title(texts.units.title),
        canDeactivate: [noOpenDialog],
        loadComponent: () => import('./pages/unit-detail').then((m) => m.UnitDetail),
      },
      {
        path: 'donors',
        data: lab,
        title: title(texts.donors.title),
        canDeactivate: [noOpenDialog],
        loadComponent: () => import('./pages/donors').then((m) => m.Donors),
      },
      {
        path: 'donors/:id',
        data: lab,
        title: title(texts.donors.title),
        canDeactivate: [noOpenDialog],
        loadComponent: () => import('./pages/donor-detail').then((m) => m.DonorDetail),
      },
      {
        path: 'reports',
        data: lab,
        title: title(texts.reports.title),
        canDeactivate: [noOpenDialog],
        loadComponent: () => import('./pages/reports').then((m) => m.Reports),
      },
      {
        path: '**',
        title: title(texts.notFound.title),
        canDeactivate: [noOpenDialog],
        loadComponent: () => import('./pages/not-found').then((m) => m.NotFound),
      },
    ],
  },
];
