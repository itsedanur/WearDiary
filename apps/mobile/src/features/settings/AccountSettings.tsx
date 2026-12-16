import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useQuery, useMutation } from '@tanstack/react-query';
import { View } from 'react-native';
import { ProviderButtons } from '@/features/auth/components/ProviderButtons';
import { AppInput, AppButton, AppText, LoadingState } from '@/components/ui';
import { account, clearSession, logout } from '@/features/auth/api/session';
import { Legal } from '@/features/auth/AuthScreen';
import { AccountForm, errorKey } from '@/features/auth/components/AccountForm';
import { useProfile, refreshMe } from '@/features/profile/profileApi';
import { Photo, Choices, PrivacyFields } from '@/features/profile/Preferences';
import { changeAppLanguage } from '@/i18n';

type Panel =
  | 'settings'
  | 'security'
  | 'edit'
  | 'styles'
  | 'goals'
  | 'privacy'
  | 'blocked'
  | 'language'
  | 'change'
  | 'deletion'
  | 'terms'
  | 'notice';
function Blocked() {
  const { t } = useTranslation();
  const list = useQuery({
    queryKey: ['blocked'],
    queryFn: () => account<{ userId: string; displayName: string }[]>('/blocked-users'),
  });
  const unblock = useMutation({
    mutationFn: async (id: string) => {
      await account('@' + id + '/block', { method: 'DELETE' });
      await list.refetch();
    },
  });
  return (
    <>
      {list.isLoading && <LoadingState />}
      {(list.error || unblock.error) && (
        <AppText tone="error">{t('account.' + errorKey(list.error ?? unblock.error))}</AppText>
      )}
      {list.data?.length === 0 && <AppText>{t('account.nobody')}</AppText>}
      {list.data?.map((row) => (
        <View key={row.userId}>
          <AppText>{row.displayName}</AppText>
          <AppButton
            disabled={unblock.isPending}
            variant="outline"
            label={t('account.unblock')}
            onPress={() => unblock.mutate(row.userId)}
          />
        </View>
      ))}
    </>
  );
}

export function AccountSettings() {
  const { t } = useTranslation();
  const [panel, open] = useState<Panel>('settings');
  const { data, refetch, error } = useProfile();
  const language = useMutation({
    mutationFn: async (preferredLanguage: 'tr' | 'en') => {
      await account('/settings', {
        method: 'PATCH',
        body: { preferredLanguage, timezoneId: Intl.DateTimeFormat().resolvedOptions().timeZone },
      });
      await changeAppLanguage(preferredLanguage);
      await refreshMe();
    },
  });
  const signOut = useMutation({ mutationFn: (all: boolean) => logout(all) });
  async function update(path: string, body: object) {
    await account(path, { method: 'PATCH', body });
    await refreshMe();
    open('settings');
  }
  const menu = (...items: Panel[]) =>
    items.map((item) => (
      <AppButton
        key={item}
        variant="outline"
        label={t('account.' + item)}
        onPress={() => open(item)}
      />
    ));
  if (error) return <AppButton label={t('account.retry')} onPress={() => void refetch()} />;
  if (!data) return <LoadingState />;
  return (
    <View style={{ gap: 14, paddingBottom: 24 }}>
      <AppText variant="heading2">{t('account.' + panel)}</AppText>
      {panel === 'settings' && (
        <>
          {menu(
            'edit',
            'styles',
            'goals',
            'privacy',
            'security',
            'language',
            'blocked',
            'terms',
            'notice',
          )}
          <AppButton
            label={t('account.logout')}
            loading={signOut.isPending}
            onPress={() => signOut.mutate(false)}
          />
        </>
      )}
      {panel === 'security' && (
        <>
          {data.hasPassword ? menu('change', 'deletion') : menu('deletion')}
          <AppButton
            label={t('account.logoutAll')}
            loading={signOut.isPending}
            onPress={() => signOut.mutate(true)}
          />
        </>
      )}
      {panel === 'edit' && (
        <>
          <Photo editable />
          <AccountForm
            name="edit"
            initial={{
              displayName: data.displayName,
              username: data.username,
              city: data.city ?? '',
              bio: data.bio ?? '',
            }}
            submit={(body) => update('', body)}
            label="save"
          />
        </>
      )}
      {panel === 'styles' && (
        <Choices
          kind="styles"
          label="save"
          initial={data.stylePreferences}
          save={(stylePreferences) => update('/onboarding', { stylePreferences })}
        />
      )}
      {panel === 'goals' && (
        <Choices
          kind="goals"
          label="save"
          initial={data.usageGoals}
          save={(usageGoals) => update('/onboarding', { usageGoals })}
        />
      )}
      {panel === 'privacy' && (
        <PrivacyFields initial={data.privacy} save={(body) => update('/privacy', body)} />
      )}
      {panel === 'blocked' && <Blocked />}
      {panel === 'language' && (
        <>
          {(['tr', 'en'] as const).map((lang) => (
            <AppButton
              key={lang}
              disabled={language.isPending}
              variant={data.settings.preferredLanguage === lang ? 'primary' : 'outline'}
              label={t('account.' + lang)}
              onPress={() => language.mutate(lang)}
            />
          ))}
          {language.error && (
            <AppText tone="error">{t('account.' + errorKey(language.error))}</AppText>
          )}
        </>
      )}
      {panel === 'change' && (
        <AccountForm
          name="change"
          submit={async (body) => {
            await account('/change-password', { method: 'POST', body });
            await clearSession();
          }}
        />
      )}
      {panel === 'deletion' && (
        <>
          <AppText tone="error">{t('account.warning')}</AppText>
          {data.hasPassword ? (
            <AccountForm
              name="deletion"
              submit={async (body) => {
                await account('', { method: 'DELETE', body });
                await clearSession();
              }}
            />
          ) : (
            <ProviderDeletion />
          )}
        </>
      )}
      {(panel === 'terms' || panel === 'notice') && <Legal notice={panel === 'notice'} />}
      {panel !== 'settings' && (
        <AppButton variant="ghost" label={t('account.back')} onPress={() => open('settings')} />
      )}
    </View>
  );
}

function ProviderDeletion() {
  const { t } = useTranslation();
  const [confirmationText, set] = useState('');
  return (
    <>
      <AppInput
        label={t('account.confirmationText')}
        value={confirmationText}
        autoCapitalize="characters"
        onChangeText={set}
      />
      {confirmationText === 'DELETE' && (
        <ProviderButtons
          onProof={async (proof) => {
            await account('', { method: 'DELETE', body: { confirmationText, ...proof } });
            await clearSession();
          }}
        />
      )}
    </>
  );
}
