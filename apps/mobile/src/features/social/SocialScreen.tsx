import React from 'react';
import { useTranslation } from 'react-i18next';

import { AppBadge, AppHeader, AppScreen, EmptyState } from '@/components/ui';

export function SocialScreen(): React.JSX.Element {
  const { t } = useTranslation();

  return (
    <AppScreen>
      <AppHeader
        eyebrow={t('common.comingSoon')}
        title={t('social.title')}
        subtitle={t('social.subtitle')}
        rightAction={<AppBadge label={t('common.phaseBadge', { phase: '6' })} variant="accent" />}
      />

      <EmptyState
        iconName="people-outline"
        title={t('social.placeholderTitle')}
        message={t('social.placeholderBody')}
      />
    </AppScreen>
  );
}
