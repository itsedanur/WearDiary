import { Ionicons } from '@expo/vector-icons';
import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Pressable, StyleSheet, View } from 'react-native';

import { AppBadge, AppBottomSheet, AppText, SuccessState } from '@/components/ui';
import { useAppPreferencesStore } from '@/store/appPreferencesStore';
import { useAppTheme } from '@/theme';

interface CreateActionItem {
  id: 'clothing' | 'outfit' | 'diary' | 'post';
  icon: keyof typeof Ionicons.glyphMap;
  titleKey: string;
  descKey: string;
  phase: string;
}

const CREATE_ACTIONS: readonly CreateActionItem[] = [
  {
    id: 'clothing',
    icon: 'shirt-outline',
    titleKey: 'create.addClothingTitle',
    descKey: 'create.addClothingDesc',
    phase: 'Phase 3',
  },
  {
    id: 'outfit',
    icon: 'layers-outline',
    titleKey: 'create.createOutfitTitle',
    descKey: 'create.createOutfitDesc',
    phase: 'Phase 4',
  },
  {
    id: 'diary',
    icon: 'book-outline',
    titleKey: 'create.addDiaryTitle',
    descKey: 'create.addDiaryDesc',
    phase: 'Phase 5',
  },
  {
    id: 'post',
    icon: 'sparkles-outline',
    titleKey: 'create.createPostTitle',
    descKey: 'create.createPostDesc',
    phase: 'Phase 6',
  },
];

export function CreateHubSheet(): React.JSX.Element {
  const { t } = useTranslation();
  const { colors, iconSizes, radii, spacing } = useAppTheme();
  const isOpen = useAppPreferencesStore((s) => s.isCreateSheetOpen);
  const closeCreateSheet = useAppPreferencesStore((s) => s.closeCreateSheet);
  const [selectedPhase, setSelectedPhase] = useState<string | null>(null);

  const handleClose = (): void => {
    setSelectedPhase(null);
    closeCreateSheet();
  };

  return (
    <AppBottomSheet
      visible={isOpen}
      title={t('create.sheetTitle')}
      subtitle={t('create.sheetSubtitle')}
      onClose={handleClose}
      closeAccessibilityLabel={t('common.close')}
    >
      <View style={{ gap: spacing.sm }}>
        {CREATE_ACTIONS.map((action) => (
          <Pressable
            key={action.id}
            onPress={() => setSelectedPhase(action.phase)}
            accessibilityRole="button"
            accessibilityLabel={t(action.titleKey)}
            style={({ pressed }) => [
              styles.actionRow,
              {
                backgroundColor: pressed ? colors.surface : colors.surfaceElevated,
                borderColor: colors.borderSubtle,
                borderRadius: radii.md,
                padding: spacing.md,
              },
            ]}
          >
            <View
              style={[styles.iconBox, { backgroundColor: colors.surface, borderRadius: radii.sm }]}
            >
              <Ionicons name={action.icon} size={iconSizes.md} color={colors.textPrimary} />
            </View>
            <View style={[styles.textWrap, { marginHorizontal: spacing.sm }]}>
              <AppText variant="heading3" style={{ fontSize: 16, lineHeight: 21 }}>
                {t(action.titleKey)}
              </AppText>
              <AppText variant="caption" tone="secondary">
                {t(action.descKey)}
              </AppText>
            </View>
            <AppBadge label={action.phase} variant="neutral" />
          </Pressable>
        ))}

        {selectedPhase ? (
          <SuccessState
            title={t('common.comingSoon')}
            message={t('create.placeholderSelected', { phase: selectedPhase })}
            style={{ marginTop: spacing.xs }}
          />
        ) : null}
      </View>
    </AppBottomSheet>
  );
}

const styles = StyleSheet.create({
  actionRow: {
    flexDirection: 'row',
    alignItems: 'center',
    borderWidth: 1,
  },
  iconBox: {
    width: 40,
    height: 40,
    alignItems: 'center',
    justifyContent: 'center',
  },
  textWrap: {
    flex: 1,
  },
});
