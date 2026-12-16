import { Platform, type TextStyle, type ViewStyle } from 'react-native';

export const palette = {
  ivory: '#FAF7F2',
  sand: '#EAE0D4',
  taupe: '#B29B87',
  mocha: '#655549',
  espresso: '#292521',
  porcelain: '#FFFDF9',
  linen: '#F3ECE2',
  sage: '#4E6B56',
  sageTint: '#E9EFEA',
  ochre: '#946B37',
  ochreTint: '#F4EDE1',
  terracotta: '#9E4742',
  terracottaTint: '#F5E8E7',
  mutedSand: '#D7CCC0',
  scrim: 'rgba(41, 37, 33, 0.45)',
} as const;

export const semanticColors = {
  background: palette.ivory,
  surface: palette.sand,
  surfaceElevated: palette.porcelain,
  surfaceSubtle: palette.linen,
  textPrimary: palette.espresso,
  textSecondary: palette.mocha,
  textInverse: palette.ivory,
  border: palette.taupe,
  borderSubtle: palette.mutedSand,
  primary: palette.espresso,
  primaryPressed: palette.mocha,
  accent: palette.taupe,
  success: palette.sage,
  successSurface: palette.sageTint,
  warning: palette.ochre,
  warningSurface: palette.ochreTint,
  error: palette.terracotta,
  errorSurface: palette.terracottaTint,
  disabled: palette.mutedSand,
  disabledText: palette.mocha,
  overlay: palette.scrim,
} as const;

export const fontFamilies = {
  serifRegular: Platform.select({
    ios: 'PlayfairDisplay_400Regular',
    android: 'PlayfairDisplay_400Regular',
    default: 'PlayfairDisplay_400Regular',
  }),
  serifMedium: Platform.select({
    ios: 'PlayfairDisplay_500Medium',
    android: 'PlayfairDisplay_500Medium',
    default: 'PlayfairDisplay_500Medium',
  }),
  serifSemiBold: Platform.select({
    ios: 'PlayfairDisplay_600SemiBold',
    android: 'PlayfairDisplay_600SemiBold',
    default: 'PlayfairDisplay_600SemiBold',
  }),
  sansRegular: Platform.select({
    ios: 'PlusJakartaSans_400Regular',
    android: 'PlusJakartaSans_400Regular',
    default: 'PlusJakartaSans_400Regular',
  }),
  sansMedium: Platform.select({
    ios: 'PlusJakartaSans_500Medium',
    android: 'PlusJakartaSans_500Medium',
    default: 'PlusJakartaSans_500Medium',
  }),
  sansSemiBold: Platform.select({
    ios: 'PlusJakartaSans_600SemiBold',
    android: 'PlusJakartaSans_600SemiBold',
    default: 'PlusJakartaSans_600SemiBold',
  }),
} as const;

export type TypographyVariant =
  'display' | 'heading1' | 'heading2' | 'heading3' | 'body' | 'caption' | 'label' | 'button';

export const typography: Record<TypographyVariant, TextStyle> = {
  display: {
    fontFamily: fontFamilies.serifSemiBold,
    fontSize: 34,
    lineHeight: 42,
    letterSpacing: -0.4,
  },
  heading1: {
    fontFamily: fontFamilies.serifSemiBold,
    fontSize: 28,
    lineHeight: 35,
    letterSpacing: -0.2,
  },
  heading2: {
    fontFamily: fontFamilies.serifMedium,
    fontSize: 22,
    lineHeight: 28,
    letterSpacing: -0.1,
  },
  heading3: {
    fontFamily: fontFamilies.sansSemiBold,
    fontSize: 18,
    lineHeight: 24,
    letterSpacing: 0,
  },
  body: {
    fontFamily: fontFamilies.sansRegular,
    fontSize: 15,
    lineHeight: 22,
    letterSpacing: 0.1,
  },
  caption: {
    fontFamily: fontFamilies.sansRegular,
    fontSize: 12,
    lineHeight: 17,
    letterSpacing: 0.25,
  },
  label: {
    fontFamily: fontFamilies.sansMedium,
    fontSize: 12,
    lineHeight: 16,
    letterSpacing: 0.8,
    textTransform: 'uppercase',
  },
  button: {
    fontFamily: fontFamilies.sansSemiBold,
    fontSize: 14,
    lineHeight: 20,
    letterSpacing: 0.5,
  },
};

export const spacing = {
  xxs: 4,
  xs: 8,
  sm: 12,
  md: 16,
  lg: 20,
  xl: 24,
  xxl: 32,
  xxxl: 44,
} as const;

export const radii = {
  xs: 4,
  sm: 8,
  md: 12,
  lg: 18,
  xl: 24,
  pill: 999,
} as const;

export const shadows: Record<'none' | 'subtle' | 'elevated', ViewStyle> = {
  none: {},
  subtle: Platform.select({
    ios: {
      shadowColor: palette.espresso,
      shadowOffset: { width: 0, height: 4 },
      shadowOpacity: 0.06,
      shadowRadius: 12,
    },
    android: {
      elevation: 2,
    },
    default: {
      shadowColor: palette.espresso,
      shadowOffset: { width: 0, height: 4 },
      shadowOpacity: 0.06,
      shadowRadius: 12,
    },
  }) as ViewStyle,
  elevated: Platform.select({
    ios: {
      shadowColor: palette.espresso,
      shadowOffset: { width: 0, height: 10 },
      shadowOpacity: 0.1,
      shadowRadius: 24,
    },
    android: {
      elevation: 6,
    },
    default: {
      shadowColor: palette.espresso,
      shadowOffset: { width: 0, height: 10 },
      shadowOpacity: 0.1,
      shadowRadius: 24,
    },
  }) as ViewStyle,
};

export const iconSizes = {
  xs: 14,
  sm: 18,
  md: 22,
  lg: 28,
  xl: 36,
} as const;

export const motionDurations = {
  instant: 120,
  quick: 200,
  editorial: 320,
  sheet: 280,
} as const;

export const theme = {
  palette,
  colors: semanticColors,
  fontFamilies,
  typography,
  spacing,
  radii,
  shadows,
  iconSizes,
  motionDurations,
} as const;

export type AppTheme = typeof theme;
