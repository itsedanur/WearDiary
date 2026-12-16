import { useMutation, useQuery } from '@tanstack/react-query';
import React from 'react';
import { View, Image } from 'react-native';
import { useTranslation } from 'react-i18next';
import { AppScreen, AppButton, AppText, LoadingState } from '@/components/ui';
import { account, logout, useSession } from '@/features/auth/api/session';
import { AccountForm, errorKey } from '@/features/auth/components/AccountForm';
import { Choices, Photo, PrivacyFields } from '@/features/profile/Preferences';
import { refreshMe, type Profile } from '@/features/profile/profileApi';
import { queryClient } from '@/lib/queryClient';

type State = Profile & { currentStep: number; completed: boolean };
const titles = ['welcome', 'profileSetup', 'styles', 'goals', 'privacy', 'finish'];
const path = '/onboarding';
export function OnboardingScreen() {
  const { t } = useTranslation();
  const query = useQuery({ queryKey: ['onboarding'], queryFn: () => account<State>(path) });
  const data = query.data;
  const step = data?.currentStep ?? 0;
  async function next(body: object = {}) {
    const complete = step === 5;
    const updated = await account<State>(
      complete ? path + '/complete' : path,
      complete ? { method: 'POST' } : { method: 'PATCH', body: { ...body, currentStep: step + 1 } },
    );
    queryClient.setQueryData(['onboarding'], updated);
    if (updated.completed) {
      await refreshMe();
      useSession.setState({ stage: 'member' });
    }
  }
  const action = useMutation({ mutationFn: () => next() });
  if (query.isLoading) return <LoadingState />;
  return (
    <AppScreen key={step} scrollable keyboardAvoiding contentStyle={{ paddingTop: 20, gap: 20 }}>
      {!data ? (
        <>
          <AppText>{t('account.' + errorKey(query.error))}</AppText>
          <AppButton label={t('account.retry')} onPress={() => void query.refetch()} />
        </>
      ) : (
        <>
          <AppText variant="caption">{t('account.step', { current: step + 1 })}</AppText>
          <View style={{ height: 4, backgroundColor: '#EAE0D4' }}>
            <View
              style={{ height: 4, width: `${(100 * (step + 1)) / 6}%`, backgroundColor: '#655549' }}
            />
          </View>
          <AppText variant="heading1">{t('account.' + titles[step])}</AppText>
          {(step === 0 || step === 5) && (
            <>
              <Image
                source={require('../../../assets/atelier.png')}
                style={{ height: 260, width: '100%', borderRadius: 18 }}
              />
              <AppText>{step === 0 ? t('account.intro') : data.displayName}</AppText>
              {action.error && (
                <AppText tone="error">{t('account.' + errorKey(action.error))}</AppText>
              )}
              <AppButton
                label={t(step === 0 ? 'account.next' : 'account.home')}
                loading={action.isPending}
                onPress={() => action.mutate()}
              />
            </>
          )}
          {step === 1 && (
            <>
              <Photo editable />
              <AccountForm
                name="setup"
                label="next"
                initial={{
                  displayName: data.displayName,
                  username: data.username,
                  bio: data.bio ?? '',
                }}
                submit={next}
              />
            </>
          )}
          {step === 2 && (
            <Choices
              key="styles"
              kind="styles"
              initial={data.stylePreferences}
              save={(stylePreferences) => next({ stylePreferences })}
            />
          )}
          {step === 3 && (
            <Choices
              key="goals"
              kind="goals"
              initial={data.usageGoals}
              save={(usageGoals) => next({ usageGoals })}
            />
          )}
          {step === 4 && (
            <PrivacyFields
              initial={data.privacy}
              label="next"
              save={(privacy) => next({ privacy })}
            />
          )}
        </>
      )}
      <AppButton
        variant="ghost"
        label={t('account.logout')}
        onPress={() => void logout().catch(() => undefined)}
      />
    </AppScreen>
  );
}
