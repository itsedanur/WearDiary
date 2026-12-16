import { Redirect } from 'expo-router';
import React from 'react';

export default function CreateRouteFallback(): React.JSX.Element {
  return <Redirect href="/(tabs)" />;
}
