import { fireEvent, render } from '@testing-library/react-native';
import React from 'react';

import {
  AppButton,
  AppInput,
  EmptyState,
  ErrorState,
  LoadingState,
  OfflineState,
  PermissionDeniedState,
  SuccessState,
} from '@/components/ui';
import { initializeI18n } from '@/i18n';
import { ThemeProvider } from '@/theme';

function renderWithTheme(ui: React.ReactElement) {
  return render(<ThemeProvider>{ui}</ThemeProvider>);
}

describe('Design System UI Components', () => {
  beforeAll(async () => {
    await initializeI18n();
  });

  it('calls onPress when AppButton is enabled and blocks when disabled or loading', async () => {
    const onPress = jest.fn();
    const { getByRole, rerender } = await renderWithTheme(
      <AppButton label="Save Look" onPress={onPress} />,
    );

    await fireEvent.press(getByRole('button', { name: 'Save Look' }));
    expect(onPress).toHaveBeenCalledTimes(1);

    await rerender(
      <ThemeProvider>
        <AppButton label="Save Look" onPress={onPress} disabled />
      </ThemeProvider>,
    );
    await fireEvent.press(getByRole('button', { name: 'Save Look' }));
    expect(onPress).toHaveBeenCalledTimes(1);

    await rerender(
      <ThemeProvider>
        <AppButton label="Save Look" onPress={onPress} loading />
      </ThemeProvider>,
    );
    expect(getByRole('button', { name: 'Save Look' }).props.accessibilityState).toMatchObject({
      disabled: true,
      busy: true,
    });
  });

  it('displays label, helper text, and error text in AppInput', async () => {
    const { getByText, rerender } = await renderWithTheme(
      <AppInput
        label="Brand"
        helperText="Optional designer name"
        value=""
        onChangeText={jest.fn()}
      />,
    );

    expect(getByText('Brand')).toBeTruthy();
    expect(getByText('Optional designer name')).toBeTruthy();

    await rerender(
      <ThemeProvider>
        <AppInput label="Brand" errorText="Brand is required" value="" onChangeText={jest.fn()} />
      </ThemeProvider>,
    );
    expect(getByText('Brand is required')).toBeTruthy();
  });

  it('renders all six screen states cleanly', async () => {
    const onRetry = jest.fn();
    const { getByTestId, getByRole } = await renderWithTheme(
      <>
        <LoadingState />
        <EmptyState />
        <ErrorState onRetry={onRetry} />
        <OfflineState />
        <PermissionDeniedState />
        <SuccessState />
      </>,
    );

    expect(getByTestId('loading-state')).toBeTruthy();
    expect(getByTestId('empty-state')).toBeTruthy();
    expect(getByTestId('error-state')).toBeTruthy();
    expect(getByTestId('offline-state')).toBeTruthy();
    expect(getByTestId('permission-denied-state')).toBeTruthy();
    expect(getByTestId('success-state')).toBeTruthy();

    await fireEvent.press(getByRole('button', { name: 'Retry' }));
    expect(onRetry).toHaveBeenCalledTimes(1);
  });
});
