import React, { createContext, useContext } from 'react';
import { theme, type AppTheme } from '@/theme/tokens';

const ThemeContext = createContext<AppTheme>(theme);

export function ThemeProvider({ children }: { children: React.ReactNode }): React.JSX.Element {
  return <ThemeContext.Provider value={theme}>{children}</ThemeContext.Provider>;
}

export function useAppTheme(): AppTheme {
  return useContext(ThemeContext);
}
