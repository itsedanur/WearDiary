import { Ionicons } from '@expo/vector-icons';
import React from 'react';
import { Modal, Pressable, StyleSheet, View } from 'react-native';

import { AppIconButton } from '@/components/ui/AppIconButton';
import { AppText } from '@/components/ui/AppText';
import { useAppTheme } from '@/theme';

export interface AppModalProps {
  visible: boolean;
  title: string;
  onClose: () => void;
  closeAccessibilityLabel: string;
  children: React.ReactNode;
}

export function AppModal({
  visible,
  title,
  onClose,
  closeAccessibilityLabel,
  children,
}: AppModalProps): React.JSX.Element {
  const { colors, iconSizes, radii, shadows, spacing } = useAppTheme();

  return (
    <Modal
      visible={visible}
      transparent
      animationType="fade"
      onRequestClose={onClose}
      statusBarTranslucent
    >
      <View style={[styles.backdrop, { backgroundColor: colors.overlay, padding: spacing.lg }]}>
        <Pressable
          style={StyleSheet.absoluteFill}
          onPress={onClose}
          accessibilityRole="button"
          accessibilityLabel={closeAccessibilityLabel}
        />
        <View
          accessibilityViewIsModal
          style={[
            styles.dialog,
            shadows.elevated,
            {
              backgroundColor: colors.surfaceElevated,
              borderRadius: radii.xl,
              borderColor: colors.borderSubtle,
              padding: spacing.xl,
            },
          ]}
        >
          <View style={styles.headerRow}>
            <AppText variant="heading2" style={styles.title}>
              {title}
            </AppText>
            <AppIconButton
              icon={<Ionicons name="close" size={iconSizes.md} color={colors.textPrimary} />}
              onPress={onClose}
              accessibilityLabel={closeAccessibilityLabel}
              variant="ghost"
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
    justifyContent: 'center',
    alignItems: 'center',
  },
  dialog: {
    width: '100%',
    maxWidth: 420,
    borderWidth: 1,
  },
  headerRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  title: {
    flex: 1,
    marginRight: 8,
  },
});
