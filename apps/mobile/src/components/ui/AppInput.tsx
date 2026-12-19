import React, { useState } from 'react';
import {
  StyleSheet,
  TextInput,
  View,
  type StyleProp,
  type TextInputProps,
  type ViewStyle,
} from 'react-native';

import { AppText } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export interface AppInputProps extends Omit<TextInputProps, 'style'> {
  label?: string;
  helperText?: string;
  errorText?: string;
  disabled?: boolean;
  containerStyle?: StyleProp<ViewStyle>;
}

export function AppInput({
  label,
  helperText,
  errorText,
  disabled = false,
  editable,
  accessibilityLabel,
  containerStyle,
  onBlur,
  onFocus,
  ...rest
}: AppInputProps): React.JSX.Element {
  const { colors, radii, spacing, typography } = useAppTheme();
  const [isFocused, setIsFocused] = useState(false);

  const isEditable = disabled ? false : (editable ?? true);
  const hasError = Boolean(errorText && errorText.trim().length > 0);

  const borderColor = hasError ? colors.error : isFocused ? colors.primary : colors.borderSubtle;

  return (
    <View style={containerStyle}>
      {label ? (
        <AppText variant="label" tone="secondary" style={{ marginBottom: spacing.xxs + 2 }}>
          {label}
        </AppText>
      ) : null}

      <TextInput
        editable={isEditable}
        accessibilityLabel={accessibilityLabel ?? label}
        accessibilityState={{ disabled: !isEditable }}
        placeholderTextColor={colors.textSecondary}
        onFocus={(event) => {
          setIsFocused(true);
          onFocus?.(event);
        }}
        onBlur={(event) => {
          setIsFocused(false);
          onBlur?.(event);
        }}
        style={[
          styles.input,
          typography.body,
          {
            backgroundColor: isEditable ? colors.surfaceElevated : colors.surfaceSubtle,
            borderColor,
            borderRadius: radii.md,
            paddingHorizontal: spacing.md,
            paddingVertical: spacing.sm,
            color: isEditable ? colors.textPrimary : colors.disabledText,
          },
        ]}
        {...rest}
      />

      {hasError ? (
        <AppText variant="caption" tone="error" style={{ marginTop: spacing.xxs }}>
          {errorText}
        </AppText>
      ) : helperText ? (
        <AppText variant="caption" tone="secondary" style={{ marginTop: spacing.xxs }}>
          {helperText}
        </AppText>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  input: {
    minHeight: 48,
    borderWidth: 1,
  },
});
