import React from 'react';
import { Image, StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { AppText } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export type AvatarSize = 'sm' | 'md' | 'lg';

export interface AppAvatarProps {
  uri?: string | null;
  initials: string;
  size?: AvatarSize;
  accessibilityLabel: string;
  style?: StyleProp<ViewStyle>;
}

const SIZE_MAP: Record<AvatarSize, number> = {
  sm: 36,
  md: 48,
  lg: 72,
};

export function AppAvatar({
  uri,
  initials,
  size = 'md',
  accessibilityLabel,
  style,
}: AppAvatarProps): React.JSX.Element {
  const { colors, fontFamilies } = useAppTheme();
  const dimension = SIZE_MAP[size];
  const displayInitials = initials.slice(0, 2).toUpperCase();

  return (
    <View
      accessibilityRole="image"
      accessibilityLabel={accessibilityLabel}
      style={[
        styles.container,
        {
          width: dimension,
          height: dimension,
          borderRadius: dimension / 2,
          backgroundColor: colors.surface,
          borderColor: colors.border,
        },
        style,
      ]}
    >
      {uri ? (
        <Image
          source={{ uri }}
          style={{ width: dimension, height: dimension, borderRadius: dimension / 2 }}
        />
      ) : (
        <AppText
          variant={size === 'lg' ? 'heading2' : 'caption'}
          style={{
            fontFamily: fontFamilies.serifMedium,
            color: colors.textPrimary,
          }}
        >
          {displayInitials}
        </AppText>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    borderWidth: 1,
    alignItems: 'center',
    justifyContent: 'center',
    overflow: 'hidden',
  },
});
