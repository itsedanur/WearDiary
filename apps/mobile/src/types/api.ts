export interface ProblemDetails {
  code?: string;
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

export type ApiErrorCode =
  | 'NETWORK_ERROR'
  | 'TIMEOUT'
  | 'CANCELLED'
  | 'BAD_REQUEST'
  | 'UNAUTHORIZED'
  | 'FORBIDDEN'
  | 'NOT_FOUND'
  | 'RATE_LIMITED'
  | 'SERVER_ERROR'
  | 'UNKNOWN';

export class ApiError extends Error {
  public readonly status: number;
  public readonly code: ApiErrorCode;
  public readonly problem?: ProblemDetails;
  public readonly traceId?: string;

  constructor(params: {
    message: string;
    status: number;
    code: ApiErrorCode;
    problem?: ProblemDetails;
  }) {
    super(params.message);
    this.name = 'ApiError';
    this.status = params.status;
    this.code = params.code;
    this.problem = params.problem;
    this.traceId = params.problem?.traceId;
  }
}

export interface SystemVersionResponse {
  service: string;
  version: string;
  environment: string;
  apiVersion: string;
  utcTimestamp: string;
}

export interface HealthResponse {
  status: string;
}
