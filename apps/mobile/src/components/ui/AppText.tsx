import React from 'react';
import { Text, type StyleProp, type TextProps, type TextStyle } from 'react-native';

import { useAppTheme, type TypographyVariant } from '@/theme';

export type TextTone = 'primary' | 'secondary' | 'inverse' | 'error' | 'success' | 'warning';

export interface AppTextProps extends TextProps {
  variant?: TypographyVariant;
  tone?: TextTone;
  align?: 'left' | 'center' | 'right';
  style?: StyleProp<TextStyle>;
}

export function AppText({
  variant = 'body',
  tone = 'primary',
  align = 'left',
  style,
  children,
  ...rest
}: AppTextProps): React.JSX.Element {
  const { colors, typography } = useAppTheme();

  const colorMap: Record<TextTone, string> = {
    primary: colors.textPrimary,
    secondary: colors.textSecondary,
    inverse: colors.textInverse,
    error: colors.error,
    success: colors.success,
    warning: colors.warning,
  };

  return (
    <Text
      allowFontScaling
      style={[typography[variant], { color: colorMap[tone], textAlign: align }, style]}
      {...rest}
    >
      {children}
    </Text>
  );
}
