import * as SecureStore from 'expo-secure-store';
import { account, clearSession, logout, restore, useSession } from '@/features/auth/api/session';
import { register, login, reset } from '@/features/auth/schemas/forms';
import { queryClient } from '@/lib/queryClient';
import { apiRequest } from '@/services/apiClient';
import { ApiError } from '@/types/api';
import { initializeI18n } from '@/i18n';

jest.mock('expo-secure-store', () => ({
  getItemAsync: jest.fn(),
  setItemAsync: jest.fn(),
  deleteItemAsync: jest.fn(),
}));
jest.mock('@/services/apiClient', () => ({ apiRequest: jest.fn() }));
const request = jest.mocked(apiRequest);
const credentials = { accessToken: 'old', refreshToken: 'first' };
const denied = new ApiError({ code: 'UNAUTHORIZED', status: 401, message: 'expired' });
beforeAll(async () => {
  await initializeI18n();
});
beforeEach(async () => {
  await clearSession();
  request.mockReset();
  jest.mocked(SecureStore.getItemAsync).mockResolvedValue(JSON.stringify(credentials));
});

it('requires matching passwords, consent and a valid username', () => {
  const data = {
    email: 'user@example.org',
    username: 'fashion_1',
    firstName: 'Ada',
    password: 'Example7',
    confirm: 'Example7',
    acceptedTermsOfService: true,
    acceptedPrivacyNotice: true,
  };
  expect(register.safeParse(data).success).toBe(true);
  for (const override of [
    { username: '_x' },
    { acceptedTermsOfService: false },
    { acceptedPrivacyNotice: false },
    { confirm: 'wrong' },
    { email: 'x' },
  ])
    expect(register.safeParse({ ...data, ...override }).success).toBe(false);
  expect(
    reset.safeParse({ token: 'a', newPassword: data.password, confirm: 'wrong' }).success,
  ).toBe(false);
  expect(login.safeParse({ emailOrUsername: ' ', password: 'x' }).success).toBe(false);
});

it.each([true, false])(
  'restores guarded navigation based on onboarding completion %s',
  async (completed) => {
    request.mockResolvedValue({
      onboardingCompleted: completed,
      settings: { preferredLanguage: 'en' },
    });
    await restore();
    expect(useSession.getState().stage).toBe(completed ? 'member' : 'onboarding');
    expect(request).toHaveBeenCalledWith(
      '/api/v1/users/me',
      expect.objectContaining({ headers: { Authorization: 'Bearer old' } }),
    );
  },
);

it('coalesces simultaneous refreshes and persists only rotated credentials', async () => {
  request.mockImplementation(async (path, options) => {
    if (path.endsWith('refresh')) return { accessToken: 'new', refreshToken: 'second', user: {} };
    if (options?.headers?.Authorization === 'Bearer old') throw denied;
    return true;
  });
  expect(await Promise.all([account(), account()])).toEqual([true, true]);
  expect(request.mock.calls.filter(([path]) => path.endsWith('refresh'))).toHaveLength(1);
  expect(SecureStore.setItemAsync).toHaveBeenCalledWith(
    expect.any(String),
    JSON.stringify({ accessToken: 'new', refreshToken: 'second' }),
    expect.any(Object),
  );
});

it('ends expired sessions, preserves credentials while offline', async () => {
  request.mockRejectedValueOnce(new Error('offline'));
  await restore();
  expect(useSession.getState().stage).toBe('offline');
  request.mockRejectedValue(denied);
  await restore();
  expect(useSession.getState().stage).toBe('expired');
});

it('clears previous user cache on logout even on transport failure', async () => {
  queryClient.setQueryData(['me'], { name: 'previous' });
  request.mockRejectedValueOnce(new Error('network'));
  await expect(logout()).rejects.toThrow();
  expect(queryClient.getQueryData(['me'])).toBeUndefined();
  expect(useSession.getState().stage).toBe('guest');
  expect(SecureStore.deleteItemAsync).toHaveBeenCalled();
});
