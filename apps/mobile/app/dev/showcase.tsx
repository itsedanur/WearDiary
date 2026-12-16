import { Redirect } from 'expo-router';
import React from 'react';

import { getMobileEnv } from '@/config/env';
import { DesignSystemShowcaseScreen } from '@/features/showcase/DesignSystemShowcaseScreen';

export default function DevShowcaseRoute(): React.JSX.Element {
  if (!getMobileEnv().isDev) {
    return <Redirect href="/(tabs)" />;
  }
  return <DesignSystemShowcaseScreen />;
}
