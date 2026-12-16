import { Ionicons } from '@expo/vector-icons';
import React from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { AppButton } from '@/components/ui/AppButton';
import { AppText } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export interface PermissionDeniedStateProps {
  title?: string;
  message?: string;
  actionLabel?: string;
  onAction?: () => void;
  style?: StyleProp<ViewStyle>;
}

export function PermissionDeniedState({
  title,
  message,
  actionLabel,
  onAction,
  style,
}: PermissionDeniedStateProps): React.JSX.Element {
  const { t } = useTranslation();
  const { colors, iconSizes, radii, spacing } = useAppTheme();

  return (
    <View
      testID="permission-denied-state"
      style={[
        styles.container,
        {
          backgroundColor: colors.surface,
          borderRadius: radii.lg,
          borderColor: colors.border,
          padding: spacing.xl,
        },
        style,
      ]}
    >
      <Ionicons name="lock-closed-outline" size={iconSizes.lg} color={colors.textSecondary} />
      <AppText variant="heading3" align="center" style={{ marginTop: spacing.sm }}>
        {title ?? t('states.permissionTitle')}
      </AppText>
      <AppText variant="body" tone="secondary" align="center" style={{ marginTop: spacing.xs }}>
        {message ?? t('states.permissionMessage')}
      </AppText>
      {actionLabel && onAction ? (
        <AppButton
          label={actionLabel}
          onPress={onAction}
          variant="secondary"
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
