import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render } from '@testing-library/react-native';
import React from 'react';
import { SafeAreaProvider } from 'react-native-safe-area-context';

import { CreateHubSheet } from '@/features/create/CreateHubSheet';
import { HomeScreen } from '@/features/home/HomeScreen';
import { ProfileScreen } from '@/features/profile/ProfileScreen';
import { SocialScreen } from '@/features/social/SocialScreen';
import { WardrobeScreen } from '@/features/wardrobe/WardrobeScreen';
import { initializeI18n } from '@/i18n';
import { useAppPreferencesStore } from '@/store/appPreferencesStore';
import { ThemeProvider } from '@/theme';

jest.mock('expo-router', () => ({
  useRouter: () => ({
    push: jest.fn(),
    back: jest.fn(),
  }),
}));

function Wrapper({ children }: { children: React.ReactNode }) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: 0 } },
  });

  return (
    <SafeAreaProvider
      initialMetrics={{
        frame: { x: 0, y: 0, width: 390, height: 844 },
        insets: { top: 44, left: 0, right: 0, bottom: 34 },
      }}
    >
      <QueryClientProvider client={client}>
        <ThemeProvider>{children}</ThemeProvider>
      </QueryClientProvider>
    </SafeAreaProvider>
  );
}

describe('Feature Screen & Navigation Smoke Tests', () => {
  beforeAll(async () => {
    await initializeI18n();
  });

  it('renders Home, Wardrobe, Social, and Profile editorial screens', async () => {
    const home = await render(
      <Wrapper>
        <HomeScreen />
      </Wrapper>,
    );
    expect(home.getByText('Your Personal Atelier')).toBeTruthy();

    const wardrobe = await render(
      <Wrapper>
        <WardrobeScreen />
      </Wrapper>,
    );
    expect(wardrobe.getByText('Digital Wardrobe')).toBeTruthy();

    const social = await render(
      <Wrapper>
        <SocialScreen />
      </Wrapper>,
    );
    expect(social.getByText('Social Wardrobe')).toBeTruthy();

    const profile = await render(
      <Wrapper>
        <ProfileScreen />
      </Wrapper>,
    );
    expect(profile.getByText('Personal Profile')).toBeTruthy();
  });

  it('opens CreateHubSheet and displays all four future creation options', async () => {
    useAppPreferencesStore.getState().openCreateSheet();

    const { getByText } = await render(
      <Wrapper>
        <CreateHubSheet />
      </Wrapper>,
    );

    expect(getByText('Add Clothing Item')).toBeTruthy();
    expect(getByText('Create Outfit')).toBeTruthy();
    expect(getByText('Add Diary Entry')).toBeTruthy();
    expect(getByText('Create Social Post')).toBeTruthy();

    await fireEvent.press(getByText('Add Clothing Item'));
    expect(getByText('This creation flow will be enabled in Phase 3.')).toBeTruthy();
  });
});
