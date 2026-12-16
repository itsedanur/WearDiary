import React from 'react';
import { useTranslation } from 'react-i18next';

import { AppBadge, AppHeader, AppScreen, EmptyState } from '@/components/ui';

export function WardrobeScreen(): React.JSX.Element {
  const { t } = useTranslation();

  return (
    <AppScreen>
      <AppHeader
        eyebrow={t('common.comingSoon')}
        title={t('wardrobe.title')}
        subtitle={t('wardrobe.subtitle')}
        rightAction={<AppBadge label={t('common.phaseBadge', { phase: '3' })} variant="accent" />}
      />

      <EmptyState
        iconName="shirt-outline"
        title={t('wardrobe.placeholderTitle')}
        message={t('wardrobe.placeholderBody')}
      />
    </AppScreen>
  );
}
