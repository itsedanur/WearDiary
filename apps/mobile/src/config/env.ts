import Constants from 'expo-constants';
import { Platform } from 'react-native';

export type AppEnvironment = 'development' | 'staging' | 'production';

export interface MobileEnvironmentConfig {
  readonly appEnv: AppEnvironment;
  readonly apiBaseUrl: string;
  readonly requestTimeoutMs: number;
  readonly isDev: boolean;
}

const DEFAULT_API_PORT = 5080;

/**
 * Resolves the local development API host across iOS Simulator, Android Emulator,
 * Web, and physical devices connected to Metro via LAN.
 */
function resolveDevelopmentApiBaseUrl(): string {
  if (Platform.OS === 'android') {
    const hostUri = Constants.expoConfig?.hostUri;
    if (hostUri) {
      const metroHost = hostUri.split(':')[0];
      if (metroHost && metroHost !== 'localhost' && metroHost !== '127.0.0.1') {
        return `http://${metroHost}:${DEFAULT_API_PORT}`;
      }
    }
    // Standard Android emulator loopback alias to host machine
    return `http://10.0.2.2:${DEFAULT_API_PORT}`;
  }

  if (Platform.OS === 'ios') {
    const hostUri = Constants.expoConfig?.hostUri;
    if (hostUri) {
      const metroHost = hostUri.split(':')[0];
      // On a physical iPhone running Expo Go, hostUri carries the Mac's LAN IP.
      if (metroHost && metroHost !== 'localhost' && metroHost !== '127.0.0.1') {
        return `http://${metroHost}:${DEFAULT_API_PORT}`;
      }
    }
    return `http://localhost:${DEFAULT_API_PORT}`;
  }

  return `http://localhost:${DEFAULT_API_PORT}`;
}

export function getMobileEnv(): MobileEnvironmentConfig {
  const extra = (Constants.expoConfig?.extra ?? {}) as {
    appEnv?: string;
    apiBaseUrl?: string | null;
    requestTimeoutMs?: number;
  };

  const appEnv: AppEnvironment =
    extra.appEnv === 'staging' || extra.appEnv === 'production' ? extra.appEnv : 'development';

  const rawConfigured = process.env.EXPO_PUBLIC_API_BASE_URL ?? extra.apiBaseUrl ?? undefined;
  const configuredBaseUrl = typeof rawConfigured === 'string' ? rawConfigured.trim() : '';

  const apiBaseUrl =
    configuredBaseUrl.length > 0
      ? configuredBaseUrl.replace(/\/+$/, '')
      : appEnv === 'development'
        ? resolveDevelopmentApiBaseUrl()
        : '';

  const rawTimeout = Number(
    process.env.EXPO_PUBLIC_REQUEST_TIMEOUT_MS ?? extra.requestTimeoutMs ?? 15000,
  );

  return {
    appEnv,
    apiBaseUrl,
    requestTimeoutMs: Number.isFinite(rawTimeout) && rawTimeout > 0 ? rawTimeout : 15000,
    isDev: __DEV__ || appEnv === 'development',
  };
}
