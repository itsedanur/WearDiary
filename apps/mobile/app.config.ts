import type { ConfigContext, ExpoConfig } from 'expo/config';

type AppEnv = 'development' | 'staging' | 'production';

const getAppEnv = (): AppEnv => {
  const raw = process.env.EXPO_PUBLIC_APP_ENV;
  if (raw === 'staging' || raw === 'production') {
    return raw;
  }
  return 'development';
};

export default ({ config }: ConfigContext): ExpoConfig => {
  const appEnv = getAppEnv();
  const appNameSuffix =
    appEnv === 'production' ? '' : appEnv === 'staging' ? ' (Staging)' : ' (Dev)';

  return {
    ...config,
    name: `WearDiary${appNameSuffix}`,
    slug: 'weardiary',
    scheme: 'weardiary',
    version: '1.0.0',
    orientation: 'portrait',
    icon: './assets/icon.png',
    userInterfaceStyle: 'light',
    backgroundColor: '#FAF7F2',
    ios: {
      usesAppleSignIn: process.env.EXPO_PUBLIC_APPLE_SIGN_IN === 'true',
      supportsTablet: true,
      bundleIdentifier:
        appEnv === 'production' ? 'com.weardiary.app' : `com.weardiary.app.${appEnv}`,
    },
    android: {
      package: appEnv === 'production' ? 'com.weardiary.app' : `com.weardiary.app.${appEnv}`,
      adaptiveIcon: {
        backgroundColor: '#FAF7F2',
        foregroundImage: './assets/android-icon-foreground.png',
        backgroundImage: './assets/android-icon-background.png',
        monochromeImage: './assets/android-icon-monochrome.png',
      },
      predictiveBackGestureEnabled: false,
    },
    web: {
      bundler: 'metro',
      output: 'single',
      favicon: './assets/favicon.png',
    },
    plugins: [
      'expo-router',
      'expo-font',
      'expo-localization',
      'expo-secure-store',
      ['expo-image-picker', { cameraPermission: false, microphonePermission: false }],
      ...(process.env.EXPO_PUBLIC_APPLE_SIGN_IN === 'true' ? ['expo-apple-authentication'] : []),
      ...(process.env.EXPO_PUBLIC_GOOGLE_IOS_SCHEME
        ? [
            [
              '@react-native-google-signin/google-signin',
              { iosUrlScheme: process.env.EXPO_PUBLIC_GOOGLE_IOS_SCHEME },
            ] as [string, { iosUrlScheme: string }],
          ]
        : []),
      [
        'expo-splash-screen',
        {
          backgroundColor: '#FAF7F2',
          image: './assets/splash-icon.png',
          imageWidth: 160,
        },
      ],
    ],
    experiments: {
      typedRoutes: true,
    },
    extra: {
      // Non-secret client configuration only. Never place API keys or secrets here.
      appEnv,
      apiBaseUrl: process.env.EXPO_PUBLIC_API_BASE_URL ?? null,
      requestTimeoutMs: Number(process.env.EXPO_PUBLIC_REQUEST_TIMEOUT_MS ?? 15000),
    },
  };
};
