import React, { useEffect, useState } from 'react';
import { Platform, Switch, View } from 'react-native';
import { useTranslation } from 'react-i18next';
import Constants from 'expo-constants';
import { AppText, AppButton, LoadingState } from '@/components/ui';
import { apiRequest } from '@/services/apiClient';
import { signIn } from '../api/session';
import { errorKey } from './AccountForm';

type ProviderAvailability = { google: boolean; apple: boolean };

function providerRuntime() {
  const runtimeReady = Platform.OS !== 'web' && Constants.executionEnvironment !== 'storeClient';
  const appleReady = runtimeReady && Platform.OS === 'ios' && process.env.EXPO_PUBLIC_APPLE_SIGN_IN === 'true';
  const googleReady =
    runtimeReady &&
    !!process.env.EXPO_PUBLIC_GOOGLE_WEB_ID &&
    (Platform.OS === 'android' ||
      (!!process.env.EXPO_PUBLIC_GOOGLE_IOS_ID && !!process.env.EXPO_PUBLIC_GOOGLE_IOS_SCHEME));
  return { appleReady, googleReady };
}

export function ProviderButtons({
  onProof,
}: {
  onProof?: (proof: { provider: number; idToken: string; rawNonce?: string }) => Promise<void>;
}) {
  const { t, i18n } = useTranslation();
  const { appleReady, googleReady } = providerRuntime();
  const [consent, set] = useState(false);
  const [busy, working] = useState(false);
  const [issue, report] = useState('');
  const [availability, setAvailability] = useState<ProviderAvailability | null>(
    appleReady || googleReady ? null : { google: false, apple: false },
  );

  useEffect(() => {
    if (!appleReady && !googleReady) return;
    let active = true;
    void apiRequest<ProviderAvailability>('/api/v1/auth/providers')
      .then((value) => {
        if (active) setAvailability(value);
      })
      .catch((error) => {
        if (active) {
          setAvailability({ google: false, apple: false });
          report(errorKey(error));
        }
      });
    return () => {
      active = false;
    };
  }, [appleReady, googleReady]);

  const google = googleReady && availability?.google === true;
  const apple = appleReady && availability?.apple === true;
  const loading = (appleReady || googleReady) && availability === null;

  if (!appleReady && !googleReady) return onProof ? <AppText>{t('account.provider')}</AppText> : null;
  if (loading) return <LoadingState />;
  if (!google && !apple)
    return (
      <View style={{ gap: 8 }}>
        <AppText tone="secondary">{t('account.provider')}</AppText>
        {!!issue && <AppText tone="error">{t('account.' + issue)}</AppText>}
      </View>
    );

  async function submit(
    payload: {
      idToken: string;
      rawNonce?: string;
      firstName?: string | null;
      lastName?: string | null;
    },
    provider: 'apple' | 'google',
  ) {
    if (onProof)
      return onProof({
        provider: provider === 'apple' ? 2 : 1,
        idToken: payload.idToken,
        rawNonce: payload.rawNonce,
      });
    await signIn(payload, provider);
  }
  async function start(provider: 'google' | 'apple') {
    if (busy) return;
    working(true);
    report('');
    const body = {
      acceptedTermsOfService: consent,
      acceptedPrivacyNotice: consent,
      preferredLanguage: i18n.language,
      timezoneId: Intl.DateTimeFormat().resolvedOptions().timeZone,
    };
    try {
      if (provider === 'google') {
        const { GoogleSignin, isSuccessResponse } =
          await import('@react-native-google-signin/google-signin');
        GoogleSignin.configure({
          webClientId: process.env.EXPO_PUBLIC_GOOGLE_WEB_ID,
          iosClientId: process.env.EXPO_PUBLIC_GOOGLE_IOS_ID,
        });
        await GoogleSignin.hasPlayServices();
        const response = await GoogleSignin.signIn();
        if (isSuccessResponse(response) && response.data.idToken)
          await submit({ ...body, idToken: response.data.idToken }, provider);
      } else {
        const Apple = await import('expo-apple-authentication');
        const Crypto = await import('expo-crypto');
        const rawNonce = Crypto.randomUUID();
        const nonce = await Crypto.digestStringAsync(Crypto.CryptoDigestAlgorithm.SHA256, rawNonce);
        const result = await Apple.signInAsync({
          nonce,
          requestedScopes: [
            Apple.AppleAuthenticationScope.EMAIL,
            Apple.AppleAuthenticationScope.FULL_NAME,
          ],
        });
        if (result.identityToken)
          await submit(
            {
              ...body,
              idToken: result.identityToken,
              rawNonce,
              firstName: result.fullName?.givenName,
              lastName: result.fullName?.familyName,
            },
            provider,
          );
      }
    } catch (error) {
      report(errorKey(error));
    } finally {
      working(false);
    }
  }
  return (
    <>
      {!onProof && (
        <View style={{ flexDirection: 'row', gap: 12 }}>
          <Switch accessibilityLabel={t('account.oauth')} value={consent} onValueChange={set} />
          <AppText style={{ flex: 1 }}>{t('account.oauth')}</AppText>
        </View>
      )}
      {consent && (
        <>
          <AppText>{t('account.termsBody')}</AppText>
          <AppText>{t('account.noticeBody')}</AppText>
        </>
      )}
      {google && (
        <AppButton
          disabled={busy}
          variant="outline"
          label={t('account.google')}
          onPress={() => void start('google')}
        />
      )}
      {apple && <AppleButton onPress={() => void start('apple')} />}
      {!!issue && <AppText tone="error">{t('account.' + issue)}</AppText>}
    </>
  );
}
function AppleButton({ onPress }: { onPress: () => void }) {
  const [sdk, set] = useState<typeof import('expo-apple-authentication')>();
  React.useEffect(() => {
    void import('expo-apple-authentication').then(async (module) => {
      if (await module.isAvailableAsync()) set(module);
    });
  }, []);
  return sdk ? (
    <sdk.AppleAuthenticationButton
      buttonType={sdk.AppleAuthenticationButtonType.SIGN_IN}
      buttonStyle={sdk.AppleAuthenticationButtonStyle.BLACK}
      cornerRadius={12}
      style={{ height: 48 }}
      onPress={onPress}
    />
  ) : null;
}
