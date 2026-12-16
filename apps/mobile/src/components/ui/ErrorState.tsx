import { Ionicons } from '@expo/vector-icons';
import React from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { AppButton } from '@/components/ui/AppButton';
import { AppText } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export interface ErrorStateProps {
  title?: string;
  message?: string;
  retryLabel?: string;
  onRetry?: () => void;
  style?: StyleProp<ViewStyle>;
}

export function ErrorState({
  title,
  message,
  retryLabel,
  onRetry,
  style,
}: ErrorStateProps): React.JSX.Element {
  const { t } = useTranslation();
  const { colors, iconSizes, radii, spacing } = useAppTheme();

  return (
    <View
      testID="error-state"
      style={[
        styles.container,
        {
          backgroundColor: colors.errorSurface,
          borderRadius: radii.lg,
          borderColor: colors.error,
          padding: spacing.xl,
        },
        style,
      ]}
    >
      <Ionicons name="alert-circle-outline" size={iconSizes.lg} color={colors.error} />
      <AppText variant="heading3" tone="error" align="center" style={{ marginTop: spacing.sm }}>
        {title ?? t('states.errorTitle')}
      </AppText>
      <AppText variant="body" tone="secondary" align="center" style={{ marginTop: spacing.xs }}>
        {message ?? t('states.errorMessage')}
      </AppText>
      {onRetry ? (
        <AppButton
          label={retryLabel ?? t('common.retry')}
          onPress={onRetry}
          variant="outline"
          style={{ marginTop: spacing.lg }}
        />
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    alignItems: 'center',
    justifyContent: 'center',
    borderWidth: 1,
  },
});
