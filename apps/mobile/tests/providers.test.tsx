import React from 'react';
import { Platform } from 'react-native';
import { render, waitFor } from '@testing-library/react-native';
import { ThemeProvider } from '@/theme';
import { initializeI18n } from '@/i18n';
import { ProviderButtons } from '@/features/auth/components/ProviderButtons';
import { apiRequest } from '@/services/apiClient';
import { ApiError } from '@/types/api';

jest.mock('@/services/apiClient', () => ({ apiRequest: jest.fn() }));
jest.mock('expo-constants', () => ({ executionEnvironment: 'standalone' }));
jest.mock('@react-native-google-signin/google-signin', () => ({}));
jest.mock('expo-apple-authentication', () => ({
  isAvailableAsync: jest.fn(async () => true),
  AppleAuthenticationButton: () => null,
  AppleAuthenticationButtonType: { SIGN_IN: 0 },
  AppleAuthenticationButtonStyle: { BLACK: 0 },
  AppleAuthenticationScope: { EMAIL: 0, FULL_NAME: 1 },
}));

const mockedApi = jest.mocked(apiRequest);
const originalOS = Platform.OS;
const env = { ...process.env };

beforeAll(async () => {
  await initializeI18n();
});

beforeEach(() => {
  Platform.OS = 'ios';
  delete process.env.EXPO_PUBLIC_GOOGLE_WEB_ID;
  delete process.env.EXPO_PUBLIC_GOOGLE_IOS_ID;
  delete process.env.EXPO_PUBLIC_GOOGLE_IOS_SCHEME;
  delete process.env.EXPO_PUBLIC_APPLE_SIGN_IN;
});

afterEach(() => {
  mockedApi.mockReset();
  Platform.OS = originalOS;
  process.env.EXPO_PUBLIC_GOOGLE_WEB_ID = env.EXPO_PUBLIC_GOOGLE_WEB_ID;
  process.env.EXPO_PUBLIC_GOOGLE_IOS_ID = env.EXPO_PUBLIC_GOOGLE_IOS_ID;
  process.env.EXPO_PUBLIC_GOOGLE_IOS_SCHEME = env.EXPO_PUBLIC_GOOGLE_IOS_SCHEME;
  process.env.EXPO_PUBLIC_APPLE_SIGN_IN = env.EXPO_PUBLIC_APPLE_SIGN_IN;
});

async function ui(onProof?: (proof: { provider: number; idToken: string; rawNonce?: string }) => Promise<void>) {
  return render(<ThemeProvider><ProviderButtons onProof={onProof} /></ThemeProvider>);
}

it('shows unavailable on link flow when provider runtime is not configured', async () => {
  const view = await ui(async () => {});
  expect(await view.findByText('Sign-in provider unavailable.')).toBeTruthy();
  expect(mockedApi).not.toHaveBeenCalled();
});

it('hides actions when backend reports providers disabled', async () => {
  process.env.EXPO_PUBLIC_APPLE_SIGN_IN = 'true';
  mockedApi.mockResolvedValue({ google: false, apple: false } as never);
  const view = await ui();
  expect(await view.findByText('Sign-in provider unavailable.')).toBeTruthy();
  expect(mockedApi).toHaveBeenCalledWith('/api/v1/auth/providers');
});

it('shows google action when backend enables google', async () => {
  process.env.EXPO_PUBLIC_GOOGLE_WEB_ID = 'web-client-id';
  process.env.EXPO_PUBLIC_GOOGLE_IOS_ID = 'ios-client-id';
  process.env.EXPO_PUBLIC_GOOGLE_IOS_SCHEME = 'com.google.test';
  mockedApi.mockResolvedValue({ google: true, apple: false } as never);
  const view = await ui();
  expect(await view.findByText('Continue with Google')).toBeTruthy();
  expect(view.queryByText('Sign-in provider unavailable.')).toBeNull();
});

it('shows unavailable and error when provider availability request fails', async () => {
  process.env.EXPO_PUBLIC_APPLE_SIGN_IN = 'true';
  mockedApi.mockRejectedValue(new ApiError({ status: 0, code: 'NETWORK_ERROR', message: 'offline' }));
  const view = await ui();
  expect(await view.findByText('Sign-in provider unavailable.')).toBeTruthy();
  await waitFor(() => expect(view.getByText('Check your connection and try again.')).toBeTruthy());
});

it('shows loading while provider availability is pending', async () => {
  process.env.EXPO_PUBLIC_APPLE_SIGN_IN = 'true';
  mockedApi.mockReturnValue(new Promise(() => {}) as Promise<never>);
  const view = await ui();
  expect(view.getByTestId('loading-state')).toBeTruthy();
});
