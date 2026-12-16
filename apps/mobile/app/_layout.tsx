import { useSession, restore } from '@/features/auth/api/session';
import {
  PlayfairDisplay_400Regular,
  PlayfairDisplay_500Medium,
  PlayfairDisplay_600SemiBold,
} from '@expo-google-fonts/playfair-display';
import {
  PlusJakartaSans_400Regular,
  PlusJakartaSans_500Medium,
  PlusJakartaSans_600SemiBold,
} from '@expo-google-fonts/plus-jakarta-sans';
import { QueryClientProvider } from '@tanstack/react-query';
import { useFonts } from 'expo-font';
import { Stack } from 'expo-router';
import * as SplashScreen from 'expo-splash-screen';
import { StatusBar } from 'expo-status-bar';
import React, { useEffect, useState } from 'react';
import { StyleSheet } from 'react-native';
import { GestureHandlerRootView } from 'react-native-gesture-handler';
import { SafeAreaProvider } from 'react-native-safe-area-context';

import { CreateHubSheet } from '@/features/create/CreateHubSheet';
import { initializeI18n } from '@/i18n';
import { queryClient } from '@/lib/queryClient';
import { ThemeProvider, palette } from '@/theme';

void SplashScreen.preventAutoHideAsync();

export default function RootLayout(): React.JSX.Element | null {
  const [fontsLoaded, fontError] = useFonts({
    PlayfairDisplay_400Regular,
    PlayfairDisplay_500Medium,
    PlayfairDisplay_600SemiBold,
    PlusJakartaSans_400Regular,
    PlusJakartaSans_500Medium,
    PlusJakartaSans_600SemiBold,
  });
  const [i18nReady, setI18nReady] = useState(false);

  useEffect(() => {
    let active = true;
    void initializeI18n().finally(() => {
      if (active) {
        setI18nReady(true);
      }
    });
    return () => {
      active = false;
    };
  }, []);

  const stage = useSession((s) => s.stage);
  useEffect(() => {
    if (i18nReady) void restore();
  }, [i18nReady]);
  const isReady = stage !== 'loading' && (fontsLoaded || Boolean(fontError)) && i18nReady;

  useEffect(() => {
    if (isReady) {
      void SplashScreen.hideAsync();
    }
  }, [isReady]);

  if (!isReady) {
    return null;
  }

  return (
    <GestureHandlerRootView style={styles.root}>
      <SafeAreaProvider>
        <QueryClientProvider client={queryClient}>
          <ThemeProvider>
            <StatusBar style="dark" />
            <Stack
              screenOptions={{
                headerShown: false,
                contentStyle: { backgroundColor: palette.ivory },
              }}
            >
              <Stack.Protected
                guard={stage === 'guest' || stage === 'expired' || stage === 'offline'}
              >
                <Stack.Screen name="(auth)/access" />
              </Stack.Protected>
              <Stack.Protected guard={stage === 'onboarding'}>
                <Stack.Screen name="(onboarding)/setup" />
              </Stack.Protected>
              <Stack.Protected guard={stage === 'member'}>
                <Stack.Screen name="(tabs)" />
                <Stack.Screen name="settings/index" />
                <Stack.Screen name="dev/showcase" />
              </Stack.Protected>
            </Stack>
            {stage === 'member' && <CreateHubSheet />}
          </ThemeProvider>
        </QueryClientProvider>
      </SafeAreaProvider>
    </GestureHandlerRootView>
  );
}

const styles = StyleSheet.create({
  root: {
    flex: 1,
    backgroundColor: palette.ivory,
  },
});
