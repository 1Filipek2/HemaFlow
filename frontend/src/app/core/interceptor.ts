import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { Connection } from './connection';
import { toApiError } from './errors';
import { Session } from './session';

export const LOGIN_URL = '/api/auth/login';

export const apiInterceptor: HttpInterceptorFn = (request, next) => {
  const session = inject(Session);
  const connection = inject(Connection);
  const token = request.url === LOGIN_URL ? null : session.token();
  const authorized = token
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      const failure = toApiError(error);
      if (failure.offline) connection.lost();
      if (failure.status === 401 && request.url !== LOGIN_URL) session.expire();
      return throwError(() => failure);
    }),
  );
};
