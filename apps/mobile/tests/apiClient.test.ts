import { apiRequest, parseProblemDetails } from '@/services/apiClient';
import { ApiError } from '@/types/api';

describe('API Client & ProblemDetails Parsing', () => {
  const originalFetch = globalThis.fetch;

  afterEach(() => {
    globalThis.fetch = originalFetch;
    jest.restoreAllMocks();
  });

  it('parses RFC 7807 ProblemDetails payloads cleanly', () => {
    const raw = JSON.stringify({
      type: 'https://weardiary.app/errors/validation',
      title: 'Validation Failed',
      status: 400,
      detail: 'One or more validation errors occurred.',
      traceId: 'trace-123',
      errors: { Name: ['Name is required'] },
    });

    const parsed = parseProblemDetails(raw, 400);
    expect(parsed?.title).toBe('Validation Failed');
    expect(parsed?.traceId).toBe('trace-123');
    expect(parsed?.errors?.Name).toEqual(['Name is required']);
  });

  it('throws typed ApiError when API returns non-2xx ProblemDetails', async () => {
    globalThis.fetch = jest.fn(async () => ({
      ok: false,
      status: 429,
      text: async () =>
        JSON.stringify({
          title: 'Too Many Requests',
          status: 429,
          detail: 'Rate limit exceeded.',
          traceId: 'trace-rate-1',
        }),
    })) as unknown as typeof fetch;

    await expect(apiRequest('/api/v1/system/version')).rejects.toMatchObject({
      name: 'ApiError',
      status: 429,
      code: 'RATE_LIMITED',
      traceId: 'trace-rate-1',
    } satisfies Partial<ApiError>);
  });

  it('throws CANCELLED ApiError when external AbortSignal is already aborted', async () => {
    const controller = new AbortController();
    controller.abort();

    await expect(
      apiRequest('/api/v1/system/version', { signal: controller.signal }),
    ).rejects.toMatchObject({
      name: 'ApiError',
      code: 'CANCELLED',
    });
  });
});
