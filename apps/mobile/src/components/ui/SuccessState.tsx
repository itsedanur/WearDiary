import { Ionicons } from '@expo/vector-icons';
import React from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { AppText } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export interface SuccessStateProps {
  title?: string;
  message?: string;
  style?: StyleProp<ViewStyle>;
}

export function SuccessState({ title, message, style }: SuccessStateProps): React.JSX.Element {
  const { t } = useTranslation();
  const { colors, iconSizes, radii, spacing } = useAppTheme();

  return (
    <View
      testID="success-state"
      accessibilityRole="status"
      style={[
        styles.banner,
        {
          backgroundColor: colors.successSurface,
          borderColor: colors.success,
          borderRadius: radii.md,
          padding: spacing.md,
        },
        style,
      ]}
    >
      <Ionicons name="checkmark-circle-outline" size={iconSizes.md} color={colors.success} />
      <View style={[styles.textWrap, { marginLeft: spacing.sm }]}>
        <AppText variant="heading3" tone="success" style={{ fontSize: 15, lineHeight: 20 }}>
          {title ?? t('states.successTitle')}
        </AppText>
        <AppText variant="caption" tone="secondary" style={{ marginTop: 2 }}>
          {message ?? t('states.successMessage')}
        </AppText>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  banner: {
    flexDirection: 'row',
    alignItems: 'center',
    borderWidth: 1,
  },
  textWrap: {
    flex: 1,
  },
});
