import { Ionicons } from '@expo/vector-icons';
import React from 'react';
import { useTranslation } from 'react-i18next';
import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { AppText } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export interface OfflineStateProps {
  title?: string;
  message?: string;
  style?: StyleProp<ViewStyle>;
}

export function OfflineState({ title, message, style }: OfflineStateProps): React.JSX.Element {
  const { t } = useTranslation();
  const { colors, iconSizes, radii, spacing } = useAppTheme();

  return (
    <View
      testID="offline-state"
      accessibilityRole="alert"
      style={[
        styles.banner,
        {
          backgroundColor: colors.warningSurface,
          borderColor: colors.warning,
          borderRadius: radii.md,
          padding: spacing.md,
        },
        style,
      ]}
    >
      <Ionicons name="cloud-offline-outline" size={iconSizes.md} color={colors.warning} />
      <View style={[styles.textWrap, { marginLeft: spacing.sm }]}>
        <AppText variant="heading3" style={{ fontSize: 15, lineHeight: 20 }}>
          {title ?? t('states.offlineTitle')}
        </AppText>
        <AppText variant="caption" tone="secondary" style={{ marginTop: 2 }}>
          {message ?? t('states.offlineMessage')}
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
