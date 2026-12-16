import { getMobileEnv } from '@/config/env';
import type { ApiErrorCode, ProblemDetails } from '@/types/api';
import { ApiError } from '@/types/api';

export type AuthHeaderProvider = () => Promise<string | null> | string | null;

export interface RequestOptions {
  binary?: boolean;
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  body?: unknown;
  headers?: Record<string, string>;
  timeoutMs?: number;
  signal?: AbortSignal;
  language?: string;
}

let authTokenProvider: AuthHeaderProvider | null = null;

/**
 * Registers the Phase 2 SecureStore access token provider without coupling
 * the HTTP transport layer to auth storage implementation details.
 */
export function registerAuthTokenProvider(provider: AuthHeaderProvider | null): void {
  authTokenProvider = provider;
}

function mapStatusToErrorCode(status: number): ApiErrorCode {
  if (status === 400 || status === 422) return 'BAD_REQUEST';
  if (status === 401) return 'UNAUTHORIZED';
  if (status === 403) return 'FORBIDDEN';
  if (status === 404) return 'NOT_FOUND';
  if (status === 429) return 'RATE_LIMITED';
  if (status >= 500) return 'SERVER_ERROR';
  return 'UNKNOWN';
}

export function parseProblemDetails(
  rawBody: string,
  fallbackStatus: number,
): ProblemDetails | undefined {
  if (!rawBody) {
    return undefined;
  }
  try {
    const parsed: unknown = JSON.parse(rawBody);
    if (parsed && typeof parsed === 'object') {
      const candidate = parsed as Record<string, unknown>;
      return {
        code: typeof candidate.code === 'string' ? candidate.code : undefined,
        type: typeof candidate.type === 'string' ? candidate.type : undefined,
        title: typeof candidate.title === 'string' ? candidate.title : undefined,
        status: typeof candidate.status === 'number' ? candidate.status : fallbackStatus,
        detail: typeof candidate.detail === 'string' ? candidate.detail : undefined,
        instance: typeof candidate.instance === 'string' ? candidate.instance : undefined,
        traceId: typeof candidate.traceId === 'string' ? candidate.traceId : undefined,
        errors:
          candidate.errors && typeof candidate.errors === 'object'
            ? (candidate.errors as Record<string, string[]>)
            : undefined,
      };
    }
  } catch {
    return undefined;
  }
  return undefined;
}

export async function apiRequest<TResponse>(
  path: string,
  options: RequestOptions = {},
): Promise<TResponse> {
  const env = getMobileEnv();
  if (!env.apiBaseUrl) {
    throw new ApiError({
      message: 'API base URL is not configured for the active environment.',
      status: 0,
      code: 'NETWORK_ERROR',
    });
  }

  const normalizedPath = path.startsWith('/') ? path : `/${path}`;
  const url = `${env.apiBaseUrl}${normalizedPath}`;
  const timeoutMs = options.timeoutMs ?? env.requestTimeoutMs;

  const controller = new AbortController();
  let timedOut = false;

  const onExternalAbort = (): void => {
    controller.abort();
  };

  if (options.signal) {
    if (options.signal.aborted) {
      throw new ApiError({
        message: 'Request was cancelled.',
        status: 0,
        code: 'CANCELLED',
      });
    }
    options.signal.addEventListener('abort', onExternalAbort, { once: true });
  }

  const timer = setTimeout(() => {
    timedOut = true;
    controller.abort();
  }, timeoutMs);

  try {
    const headers: Record<string, string> = {
      Accept: 'application/json, application/problem+json',
      ...options.headers,
    };

    if (options.language) {
      headers['Accept-Language'] = options.language;
    }

    if (options.body !== undefined && !(options.body instanceof Blob)) {
      headers['Content-Type'] = 'application/json';
    }

    if (authTokenProvider) {
      const token = await authTokenProvider();
      if (token) {
        headers.Authorization = `Bearer ${token}`;
      }
    }

    const response = await fetch(url, {
      method: options.method ?? 'GET',
      headers,
      body:
        options.body instanceof Blob
          ? options.body
          : options.body !== undefined
            ? JSON.stringify(options.body)
            : undefined,
      signal: controller.signal,
    });

    if (response.ok && options.binary) return (await response.blob()) as TResponse;
    const rawText = await response.text();

    if (!response.ok) {
      const problem = parseProblemDetails(rawText, response.status);
      throw new ApiError({
        message:
          problem?.detail ?? problem?.title ?? `Request failed with status ${response.status}`,
        status: response.status,
        code: mapStatusToErrorCode(response.status),
        problem,
      });
    }

    if (!rawText) {
      return undefined as TResponse;
    }

    return JSON.parse(rawText) as TResponse;
  } catch (error: unknown) {
    if (error instanceof ApiError) {
      throw error;
    }
    if (error instanceof Error && error.name === 'AbortError') {
      throw new ApiError({
        message: timedOut ? 'Request timed out.' : 'Request was cancelled.',
        status: 0,
        code: timedOut ? 'TIMEOUT' : 'CANCELLED',
      });
    }
    throw new ApiError({
      message: error instanceof Error ? error.message : 'Network request failed.',
      status: 0,
      code: 'NETWORK_ERROR',
    });
  } finally {
    clearTimeout(timer);
    if (options.signal) {
      options.signal.removeEventListener('abort', onExternalAbort);
    }
  }
}
