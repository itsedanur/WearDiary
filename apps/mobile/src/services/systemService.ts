import { apiRequest } from '@/services/apiClient';
import type { HealthResponse, SystemVersionResponse } from '@/types/api';

export const systemService = {
  getVersion: (signal?: AbortSignal): Promise<SystemVersionResponse> =>
    apiRequest<SystemVersionResponse>('/api/v1/system/version', { signal }),

  getReadiness: (signal?: AbortSignal): Promise<HealthResponse> =>
    apiRequest<HealthResponse>('/health/ready', { signal }),
};
