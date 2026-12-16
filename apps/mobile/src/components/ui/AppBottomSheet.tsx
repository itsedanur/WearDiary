import { Ionicons } from '@expo/vector-icons';
import React from 'react';
import { Modal, Pressable, StyleSheet, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { AppIconButton } from '@/components/ui/AppIconButton';
import { AppText } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export interface AppBottomSheetProps {
  visible: boolean;
  title: string;
  subtitle?: string;
  onClose: () => void;
  closeAccessibilityLabel: string;
  children: React.ReactNode;
}

export function AppBottomSheet({
  visible,
  title,
  subtitle,
  onClose,
  closeAccessibilityLabel,
  children,
}: AppBottomSheetProps): React.JSX.Element {
  const { colors, iconSizes, radii, shadows, spacing } = useAppTheme();
  const insets = useSafeAreaInsets();

  return (
    <Modal
      visible={visible}
      transparent
      animationType="slide"
      onRequestClose={onClose}
      statusBarTranslucent
    >
      <View style={[styles.backdrop, { backgroundColor: colors.overlay }]}>
        <Pressable
          style={styles.dismissArea}
          onPress={onClose}
          accessibilityRole="button"
          accessibilityLabel={closeAccessibilityLabel}
        />
        <View
          accessibilityViewIsModal
          style={[
            styles.sheet,
            shadows.elevated,
            {
              backgroundColor: colors.background,
              borderTopLeftRadius: radii.xl,
              borderTopRightRadius: radii.xl,
              borderColor: colors.borderSubtle,
              paddingHorizontal: spacing.lg,
              paddingTop: spacing.sm,
              paddingBottom: Math.max(insets.bottom, spacing.lg) + spacing.sm,
            },
          ]}
        >
          <View style={[styles.handle, { backgroundColor: colors.border }]} />
          <View style={[styles.headerRow, { marginTop: spacing.sm }]}>
            <View style={styles.titleWrap}>
              <AppText variant="heading2">{title}</AppText>
              {subtitle ? (
                <AppText variant="caption" tone="secondary" style={{ marginTop: spacing.xxs }}>
                  {subtitle}
                </AppText>
              ) : null}
            </View>
            <AppIconButton
              icon={<Ionicons name="close" size={iconSizes.md} color={colors.textPrimary} />}
              onPress={onClose}
              accessibilityLabel={closeAccessibilityLabel}
              variant="subtle"
            />
          </View>
          <View style={{ marginTop: spacing.md }}>{children}</View>
        </View>
      </View>
    </Modal>
  );
}

const styles = StyleSheet.create({
  backdrop: {
    flex: 1,
    justifyContent: 'flex-end',
  },
  dismissArea: {
    flex: 1,
  },
  sheet: {
    borderTopWidth: 1,
  },
  handle: {
    width: 40,
    height: 4,
    borderRadius: 2,
    alignSelf: 'center',
  },
  headerRow: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    justifyContent: 'space-between',
  },
  titleWrap: {
    flex: 1,
    marginRight: 12,
  },
});
