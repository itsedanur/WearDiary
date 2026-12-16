import { ProviderButtons } from './components/ProviderButtons';
import { useLocalSearchParams } from 'expo-router';
import React, { useState } from 'react';
import { Image } from 'react-native';
import { useTranslation } from 'react-i18next';
import { AppScreen, AppText, AppButton, AppInput } from '@/components/ui';
import { auth, signIn, useSession, restore, clearSession } from './api/session';
import { AccountForm, type Values, errorKey } from './components/AccountForm';

type Page = 'welcome' | 'register' | 'login' | 'verify' | 'forgot' | 'reset';
export function Legal({ notice }: { notice: boolean }) {
  const { t } = useTranslation();
  return <AppText>{t(notice ? 'account.noticeBody' : 'account.termsBody')}</AppText>;
}
export function AuthScreen() {
  const stage = useSession((s) => s.stage);
  const { screen } = useLocalSearchParams<{ screen?: string }>();
  return (
    <Guest
      key={screen}
      initial={
        screen === 'login' ||
        screen === 'register' ||
        screen === 'verify' ||
        screen === 'forgot' ||
        screen === 'reset'
          ? screen
          : stage === 'expired'
            ? 'login'
            : 'welcome'
      }
    />
  );
}
function Guest({ initial }: { initial: Page }) {
  const { t, i18n } = useTranslation();
  const stage = useSession((s) => s.stage);
  const [page, go] = useState<Page>(initial);
  const [email, setEmail] = useState('');
  const [feedback, setFeedback] = useState('');
  const [legal, setLegal] = useState<'terms' | 'notice'>();
  function open(next: Page) {
    setFeedback('');
    setLegal(undefined);
    go(next);
  }
  function verify(address: string) {
    setEmail(address.includes('@') ? address : '');
    open('verify');
  }
  async function submit(values: Values) {
    switch (page) {
      case 'login':
        return signIn(values);
      case 'register':
        await auth('register', {
          ...values,
          preferredLanguage: i18n.language,
          timezoneId: Intl.DateTimeFormat().resolvedOptions().timeZone,
        });
        verify(String(values.email));
        break;
      case 'verify':
        await auth('verify-email', values);
        open('login');
        break;
      case 'forgot':
        await auth('forgot-password', values);
        open('reset');
        break;
      case 'reset':
        await auth('reset-password', values);
        open('login');
        break;
    }
  }
  const link = (target: Page) => (
    <AppButton variant="ghost" label={t('account.' + target)} onPress={() => open(target)} />
  );
  if (stage === 'offline')
    return (
      <AppScreen>
        <AppText>{t('account.offline')}</AppText>
        <AppButton label={t('account.retry')} onPress={() => void restore()} />
        <AppButton
          variant="ghost"
          label={t('account.logout')}
          onPress={() => void clearSession()}
        />
      </AppScreen>
    );
  return (
    <AppScreen key={page} scrollable keyboardAvoiding contentStyle={{ gap: 16, paddingTop: 16 }}>
      <AppText align="center" variant="heading2">
        {t('brand.name')}
      </AppText>
      {page === 'welcome' && (
        <Image
          source={require('../../../assets/atelier.png')}
          style={{ width: '100%', height: 280, resizeMode: 'cover', borderRadius: 18 }}
        />
      )}
      <AppText variant="heading1">{t('account.' + page)}</AppText>
      {page === 'welcome' ? (
        <>
          <AppText tone="secondary">{t('account.intro')}</AppText>
          <AppButton fullWidth label={t('account.register')} onPress={() => open('register')} />
          {link('login')}
        </>
      ) : (
        <>
          {stage === 'expired' && page === 'login' && <AppText>{t('account.expired')}</AppText>}
          {(page === 'verify' || page === 'reset') && <AppText>{t('account.check')}</AppText>}
          <AccountForm
            key={page}
            name={page}
            label={page === 'forgot' ? 'send' : undefined}
            submit={submit}
            onUnverified={verify}
          >
            {page === 'register' && (
              <>
                {(['terms', 'notice'] as const).map((item) => (
                  <AppButton
                    key={item}
                    variant="ghost"
                    label={t('account.' + item)}
                    onPress={() => setLegal(item === legal ? undefined : item)}
                  />
                ))}
                {legal && <Legal notice={legal === 'notice'} />}
              </>
            )}
          </AccountForm>
          {page === 'login' && (
            <>
              <ProviderButtons />
              {link('forgot')}
              {link('verify')}
              {link('register')}
            </>
          )}
          {page === 'verify' && (
            <>
              <AppInput
                label={t('account.email')}
                value={email}
                onChangeText={setEmail}
                autoCapitalize="none"
              />
              <AppButton
                variant="outline"
                label={t('account.resend')}
                onPress={() =>
                  void auth('resend-verification', { email })
                    .then(() => setFeedback('check'))
                    .catch((e) => setFeedback(errorKey(e)))
                }
              />
              {!!feedback && <AppText>{t('account.' + feedback)}</AppText>}
            </>
          )}
          {page === 'forgot' && link('reset')}
          <AppButton
            variant="ghost"
            label={t('account.back')}
            onPress={() => open(page === 'register' || page === 'login' ? 'welcome' : 'login')}
          />
        </>
      )}
    </AppScreen>
  );
}
