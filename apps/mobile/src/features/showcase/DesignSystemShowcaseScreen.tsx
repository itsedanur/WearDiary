import { Ionicons } from '@expo/vector-icons';
import { useRouter } from 'expo-router';
import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View } from 'react-native';

import {
  AppAvatar,
  AppBadge,
  AppButton,
  AppCard,
  AppDivider,
  AppHeader,
  AppIconButton,
  AppInput,
  AppModal,
  AppScreen,
  AppText,
  EmptyState,
  ErrorState,
  LoadingState,
  OfflineState,
  PermissionDeniedState,
  SuccessState,
} from '@/components/ui';
import { useAppTheme } from '@/theme';

export function DesignSystemShowcaseScreen(): React.JSX.Element {
  const { t } = useTranslation();
  const router = useRouter();
  const { colors, iconSizes, palette, radii, spacing } = useAppTheme();

  const [sampleName, setSampleName] = useState('');
  const [showError, setShowError] = useState(false);
  const [modalVisible, setModalVisible] = useState(false);

  const swatches = [
    { name: 'Ivory', hex: palette.ivory },
    { name: 'Sand', hex: palette.sand },
    { name: 'Taupe', hex: palette.taupe },
    { name: 'Mocha', hex: palette.mocha },
    { name: 'Espresso', hex: palette.espresso },
  ] as const;

  return (
    <AppScreen keyboardAvoiding>
      <AppHeader
        eyebrow="DEV ONLY"
        title={t('showcase.title')}
        subtitle={t('showcase.subtitle')}
        leftAction={
          <AppIconButton
            icon={<Ionicons name="arrow-back" size={iconSizes.md} color={colors.textPrimary} />}
            onPress={() => router.back()}
            accessibilityLabel={t('common.close')}
          />
        }
      />

      <AppCard variant="outlined" style={{ marginBottom: spacing.lg }}>
        <AppText variant="heading3" style={{ marginBottom: spacing.sm }}>
          {t('showcase.paletteTitle')}
        </AppText>
        <View style={styles.swatchGrid}>
          {swatches.map((swatch) => (
            <View key={swatch.name} style={styles.swatchItem}>
              <View
                style={[
                  styles.swatchBox,
                  {
                    backgroundColor: swatch.hex,
                    borderColor: colors.borderSubtle,
                    borderRadius: radii.md,
                  },
                ]}
              />
              <AppText variant="caption" style={{ marginTop: spacing.xxs }}>
                {swatch.name}
              </AppText>
              <AppText variant="caption" tone="secondary">
                {swatch.hex}
              </AppText>
            </View>
          ))}
        </View>
      </AppCard>

      <AppCard variant="outlined" style={{ marginBottom: spacing.lg }}>
        <AppText variant="heading3" style={{ marginBottom: spacing.sm }}>
          {t('showcase.typographyTitle')}
        </AppText>
        <AppText variant="display">Display Serif</AppText>
        <AppText variant="heading1">Heading 1 Serif</AppText>
        <AppText variant="heading2">Heading 2 Serif</AppText>
        <AppText variant="heading3">Heading 3 Sans</AppText>
        <AppText variant="body">Body Sans — Editorial wardrobe storytelling.</AppText>
        <AppText variant="caption" tone="secondary">
          Caption — Metadata & details
        </AppText>
        <AppText variant="label" tone="secondary">
          LABEL TOKEN
        </AppText>
      </AppCard>

      <AppCard variant="outlined" style={{ marginBottom: spacing.lg }}>
        <AppText variant="heading3" style={{ marginBottom: spacing.sm }}>
          {t('showcase.buttonsTitle')}
        </AppText>
        <View style={{ gap: spacing.sm }}>
          <AppButton label="Primary Editorial" onPress={() => setModalVisible(true)} fullWidth />
          <AppButton label="Secondary Sand" onPress={() => {}} variant="secondary" fullWidth />
          <AppButton label="Outline Espresso" onPress={() => {}} variant="outline" fullWidth />
          <AppButton label="Disabled" onPress={() => {}} disabled fullWidth />
        </View>
        <AppDivider />
        <View style={styles.badgeRow}>
          <AppAvatar initials="ED" size="sm" accessibilityLabel="Sample avatar" />
          <AppBadge label="Neutral" variant="neutral" />
          <AppBadge label="Taupe" variant="accent" />
          <AppBadge label="Success" variant="success" />
          <AppBadge label="Warning" variant="warning" />
          <AppBadge label="Error" variant="error" />
        </View>
      </AppCard>

      <AppCard variant="outlined" style={{ marginBottom: spacing.lg }}>
        <AppText variant="heading3" style={{ marginBottom: spacing.sm }}>
          {t('showcase.inputsTitle')}
        </AppText>
        <AppInput
          label={t('showcase.sampleInputLabel')}
          placeholder={t('showcase.sampleInputPlaceholder')}
          helperText={t('showcase.sampleInputHelper')}
          errorText={showError ? t('showcase.sampleInputError') : undefined}
          value={sampleName}
          onChangeText={setSampleName}
        />
        <View style={{ marginTop: spacing.md, gap: spacing.sm }}>
          <AppButton
            label={t('showcase.toggleError')}
            onPress={() => setShowError((prev) => !prev)}
            variant="outline"
            fullWidth
          />
          <AppButton
            label={t('showcase.openModal')}
            onPress={() => setModalVisible(true)}
            variant="secondary"
            fullWidth
          />
        </View>
      </AppCard>

      <View style={{ gap: spacing.md }}>
        <AppText variant="heading3">{t('showcase.statesTitle')}</AppText>
        <LoadingState />
        <EmptyState />
        <ErrorState onRetry={() => {}} />
        <OfflineState />
        <PermissionDeniedState actionLabel={t('common.retry')} onAction={() => {}} />
        <SuccessState />
      </View>

      <AppModal
        visible={modalVisible}
        title={t('showcase.modalTitle')}
        onClose={() => setModalVisible(false)}
        closeAccessibilityLabel={t('common.close')}
      >
        <AppText variant="body" tone="secondary">
          {t('showcase.modalBody')}
        </AppText>
      </AppModal>
    </AppScreen>
  );
}

const styles = StyleSheet.create({
  swatchGrid: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 12,
  },
  swatchItem: {
    width: 72,
  },
  swatchBox: {
    width: 72,
    height: 48,
    borderWidth: 1,
  },
  badgeRow: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    alignItems: 'center',
    gap: 8,
  },
});
