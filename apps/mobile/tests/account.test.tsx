import React from 'react';
import { fireEvent, render, waitFor } from '@testing-library/react-native';
import { QueryClientProvider } from '@tanstack/react-query';
import { SafeAreaProvider } from 'react-native-safe-area-context';
import { ThemeProvider } from '@/theme';
import { initializeI18n } from '@/i18n';
import { queryClient } from '@/lib/queryClient';
import { account } from '@/features/auth/api/session';
import { OnboardingScreen } from '@/features/onboarding/OnboardingScreen';
import { PrivacyFields } from '@/features/profile/Preferences';
import { AccountForm, errorKey } from '@/features/auth/components/AccountForm';
import { ApiError } from '@/types/api';

jest.mock('@/features/auth/api/session', () => ({ account: jest.fn() }));
beforeAll(async () => {
  await initializeI18n();
});
afterEach(() => queryClient.clear());

async function view(screen: React.ReactNode) {
  return render(
    <SafeAreaProvider
      initialMetrics={{
        frame: { x: 0, y: 0, width: 390, height: 844 },
        insets: { top: 44, bottom: 34, left: 0, right: 0 },
      }}
    >
      <QueryClientProvider client={queryClient}>
        <ThemeProvider>{screen}</ThemeProvider>
      </QueryClientProvider>
    </SafeAreaProvider>,
  );
}

it('resumes the stored style step and saves multiple choices before advancing', async () => {
  const client = jest.mocked(account);
  client
    .mockResolvedValueOnce({ currentStep: 2, stylePreferences: ['Classic'] })
    .mockResolvedValueOnce({ currentStep: 3, usageGoals: [] });
  const screen = await view(<OnboardingScreen />);
  await fireEvent.press(await screen.findByText('Minimalist'));
  await fireEvent.press(screen.getByText('Continue'));
  await waitFor(() =>
    expect(client).toHaveBeenCalledWith('/onboarding', {
      method: 'PATCH',
      body: { currentStep: 3, stylePreferences: ['Classic', 'Minimalist'] },
    }),
  );
  expect(await screen.findByText('What brings you here?')).toBeTruthy();
});

it('submits selected visibility and omits the server media version', async () => {
  const save = jest.fn(async (_values: Record<string, number>) => undefined);
  const screen = await view(
    <PrivacyFields initial={{ profileVisibility: 1, mediaAccessVersion: 3 }} save={save} />,
  );
  await fireEvent.press(screen.getByText('Only me'));
  await fireEvent.press(screen.getByText('Save'));
  await waitFor(() => expect(save.mock.calls[0]?.[0]).toEqual({ profileVisibility: 0 }));
});

it('translates API status and machine codes without exposing response details', () => {
  expect(errorKey(new ApiError({ status: 429, code: 'RATE_LIMITED', message: 'x' }))).toBe('limit');
  expect(
    errorKey(
      new ApiError({
        status: 403,
        code: 'FORBIDDEN',
        message: 'x',
        problem: { code: 'auth.account_disabled' },
      }),
    ),
  ).toBe('disabled');
});

it('keeps password confirmation local and marketing disabled until opted in', async () => {
  const submit = jest.fn(async (_payload: Record<string, string | boolean>) => undefined);
  const screen = await view(<AccountForm name="register" submit={submit} />);
  const fields = {
    Email: 'member@example.org',
    'First name': 'Ada',
    Username: 'atelier_14',
    Password: 'TestCase78',
    'Confirm password': 'TestCase78',
  };
  for (const [label, value] of Object.entries(fields))
    await fireEvent.changeText(screen.getByLabelText(label), value);
  await fireEvent.press(screen.getByText('Create account'));
  expect(submit).not.toHaveBeenCalled();
  for (const label of ['I accept the terms of service.', 'I have read the privacy notice.'])
    await fireEvent(screen.getByLabelText(label), 'valueChange', true);
  await fireEvent.press(screen.getByText('Create account'));
  await waitFor(() => expect(submit).toHaveBeenCalledTimes(1));
  expect(submit.mock.calls[0]?.[0]).not.toHaveProperty('confirm');
  expect(submit.mock.calls[0]?.[0]).toHaveProperty('marketingConsent', false);
});
