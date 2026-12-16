import { useMutation, useQuery } from '@tanstack/react-query';
import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { View, Image, Pressable } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { AppText, AppButton } from '@/components/ui';
import { account } from '@/features/auth/api/session';
import { choosePhoto, refreshMe, thumbnail, useProfile, type Privacy } from './profileApi';
import styles from '@/features/onboarding/styles.json';
import goals from '@/features/onboarding/goals.json';
import { errorKey } from '@/features/auth/components/AccountForm';

export function Photo({ editable = false }: { editable?: boolean }) {
  const { t } = useTranslation();
  const path = useProfile().data?.avatarThumbnailUrl;
  const image = useQuery({
    queryKey: ['me', 'image', path],
    queryFn: () => thumbnail(path!),
    enabled: !!path,
    gcTime: 0,
  });
  const action = useMutation({
    mutationFn: async (remove: boolean) => {
      if (!remove) return choosePhoto();
      await account('/avatar', { method: 'DELETE' });
      await refreshMe();
    },
  });
  return (
    <>
      {path && image.data && (
        <Image
          accessibilityLabel={t('account.photoAlt')}
          source={{ uri: image.data }}
          style={{ width: 104, height: 104, borderRadius: 52, alignSelf: 'center' }}
        />
      )}
      {editable && (
        <>
          <AppButton
            label={t('account.photo')}
            variant="outline"
            loading={action.isPending}
            onPress={() => action.mutate(false)}
          />
          {path && (
            <AppButton
              variant="ghost"
              disabled={action.isPending}
              label={t('account.remove')}
              onPress={() => action.mutate(true)}
            />
          )}
        </>
      )}
      {(action.error || image.error) && (
        <AppText tone="error">
          {t(action.error?.message === 'permission' ? 'account.permission' : 'account.upload')}
        </AppText>
      )}
    </>
  );
}

export function PrivacyFields({
  initial,
  save,
  label = 'save',
}: {
  initial: Privacy;
  save: (data: Privacy) => Promise<void>;
  label?: string;
}) {
  const { t } = useTranslation();
  const [values, set] = useState<Privacy>(() =>
    Object.fromEntries(Object.entries(initial).filter(([k]) => k.endsWith('Visibility'))),
  );
  const update = useMutation({ mutationFn: save });
  return (
    <>
      <AppText tone="secondary">{t('account.privacyIntro')}</AppText>
      {Object.entries(values).map(([key, level]) => (
        <View key={key} style={{ gap: 8 }}>
          <AppText variant="heading3">{t('account.' + key)}</AppText>
          <View
            style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 6 }}
            accessibilityRole="radiogroup"
          >
            {[0, 1, 2, 3].map((n) => (
              <Pressable
                key={n}
                accessibilityRole="radio"
                accessibilityState={{ checked: level === n }}
                onPress={() => set({ ...values, [key]: n })}
                style={{
                  paddingHorizontal: 12,
                  justifyContent: 'center',
                  minHeight: 44,
                  borderRadius: 24,
                  backgroundColor: n === level ? '#292521' : '#EAE0D4',
                }}
              >
                <AppText variant="caption" tone={n === level ? 'inverse' : 'primary'}>
                  {t('account.visibility' + n)}
                </AppText>
              </Pressable>
            ))}
          </View>
        </View>
      ))}
      {update.error && <AppText tone="error">{t('account.' + errorKey(update.error))}</AppText>}
      <AppButton
        loading={update.isPending}
        label={t('account.' + label)}
        onPress={() => update.mutate(values)}
      />
    </>
  );
}

export function Choices({
  kind,
  initial,
  save,
  label = 'next',
}: {
  kind: 'styles' | 'goals';
  initial: string[];
  save: (data: string[]) => Promise<void>;
  label?: string;
}) {
  const { t } = useTranslation();
  const [selected, set] = useState(initial);
  const update = useMutation({ mutationFn: save });
  const fashion = kind === 'styles';
  const swatches = [
    '#b7ac9c',
    '#403730',
    '#716963',
    '#47505b',
    '#a28360',
    '#39383f',
    '#7f94a1',
    '#532c39',
    '#57755d',
    '#b36744',
    '#836a58',
    '#564475',
    '#ba9866',
    '#ba818a',
    '#456b76',
  ];
  return (
    <>
      <AppText tone="secondary">{t('account.multi')}</AppText>
      <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 10 }}>
        {(fashion ? styles : goals).map((value, i) => {
          const checked = selected.includes(value);
          return (
            <Pressable
              key={value}
              accessibilityRole="checkbox"
              accessibilityState={{ checked }}
              onPress={() =>
                set(checked ? selected.filter((s) => s !== value) : [...selected, value])
              }
              style={{
                width: fashion ? '48%' : '100%',
                padding: 14,
                gap: 8,
                borderRadius: 14,
                backgroundColor: checked ? '#EAE0D4' : '#fff',
                borderWidth: 1,
                borderColor: checked ? '#655549' : '#EAE0D4',
              }}
            >
              <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
                {fashion && (
                  <View
                    style={{
                      width: 28,
                      height: 28,
                      borderRadius: 14,
                      backgroundColor: swatches[i],
                    }}
                  />
                )}
                <Ionicons
                  name={checked ? 'checkmark-circle' : 'ellipse-outline'}
                  size={22}
                  color="#655549"
                />
              </View>
              <AppText>{t('account.' + kind + i)}</AppText>
            </Pressable>
          );
        })}
      </View>
      {update.error && <AppText tone="error">{t('account.' + errorKey(update.error))}</AppText>}
      <AppButton
        loading={update.isPending}
        label={t('account.' + label)}
        onPress={() => update.mutate(selected)}
      />
      {label === 'next' && (
        <AppButton
          disabled={update.isPending}
          variant="ghost"
          label={t('account.skip')}
          onPress={() => update.mutate(initial)}
        />
      )}
    </>
  );
}
