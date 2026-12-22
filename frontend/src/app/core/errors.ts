import { HttpErrorResponse } from '@angular/common/http';
import { lookup, texts } from './texts';

interface Problem {
  code?: unknown;
  errors?: unknown;
}

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    readonly fields: readonly string[],
  ) {
    super(code);
  }

  get offline(): boolean {
    return this.code === 'OFFLINE';
  }

  get text(): string {
    return lookup(texts.errors, this.code) ?? texts.errors.UNKNOWN;
  }
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error;
  if (!(error instanceof HttpErrorResponse)) return new ApiError(0, 'UNKNOWN', []);
  const problem: Problem | null =
    typeof error.error === 'object' && error.error !== null ? (error.error as Problem) : null;
  if (typeof problem?.code !== 'string') return new ApiError(error.status, 'OFFLINE', []);
  const fields =
    typeof problem.errors === 'object' && problem.errors !== null
      ? Object.keys(problem.errors).map((key) => key.replace(/^\$\.?/, '').toLowerCase())
      : [];
  return new ApiError(error.status, problem.code, fields);
}
