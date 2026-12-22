import { inject } from '@angular/core';
import { CanActivateFn, CanDeactivateFn, Router } from '@angular/router';
import { Dialogs } from '../shared/dialogs';
import { Session } from './session';

export const signedIn: CanActivateFn = (_, state) =>
  inject(Session).signedIn() ||
  inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });

export const signedOut: CanActivateFn = () =>
  !inject(Session).signedIn() || inject(Router).createUrlTree(['/overview']);

export const noOpenDialog: CanDeactivateFn<unknown> = () =>
  !inject(Session).signedIn() || !inject(Dialogs).closeInsteadOfLeaving();
