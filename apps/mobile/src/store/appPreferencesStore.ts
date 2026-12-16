import { create } from 'zustand';

export type SupportedLocale = 'en' | 'tr';

interface AppPreferencesState {
  preferredLocale: SupportedLocale | null;
  isCreateSheetOpen: boolean;
  setPreferredLocale: (locale: SupportedLocale) => void;
  openCreateSheet: () => void;
  closeCreateSheet: () => void;
}

/**
 * Global client-only UI state. Server state belongs exclusively in TanStack Query.
 */
export const useAppPreferencesStore = create<AppPreferencesState>((set) => ({
  preferredLocale: null,
  isCreateSheetOpen: false,
  setPreferredLocale: (preferredLocale) => set({ preferredLocale }),
  openCreateSheet: () => set({ isCreateSheetOpen: true }),
  closeCreateSheet: () => set({ isCreateSheetOpen: false }),
}));
