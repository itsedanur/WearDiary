import { useAppPreferencesStore } from '@/store/appPreferencesStore';
import * as SecureStore from 'expo-secure-store';
import { Platform } from 'react-native';
import { create } from 'zustand';
import { queryClient } from '@/lib/queryClient';
import { apiRequest, type RequestOptions } from '@/services/apiClient';
import { ApiError } from '@/types/api';
import { changeAppLanguage } from '@/i18n';

type Tokens = { accessToken: string; refreshToken: string };
type Session = Tokens & { user: { onboardingCompleted: boolean; preferredLanguage: string } };
type Stage = 'loading' | 'offline' | 'guest' | 'expired' | 'onboarding' | 'member';
export const useSession = create<{ stage: Stage }>(() => ({ stage: 'loading' }));
const key = 'weardiary.session.v1';
const web = Platform.OS === 'web';
let transient: Tokens | null = null;
let generation = 0;
let flight: Promise<Tokens> | undefined;
let writes = Promise.resolve();
function save(value: Tokens | null) {
  const write = async () => {
    if (web) {
      transient = value;
      return;
    }
    if (value)
      await SecureStore.setItemAsync(key, JSON.stringify(value), {
        keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
      });
    else await SecureStore.deleteItemAsync(key);
  };
  writes = writes.then(write, write);
  return writes;
}
async function read(): Promise<Tokens | null> {
  await writes;
  if (web) return transient;
  const raw = await SecureStore.getItemAsync(key);
  return raw ? JSON.parse(raw) : null;
}
export async function clearSession(stage: 'guest' | 'expired' = 'guest') {
  generation++;
  flight = undefined;
  queryClient.clear();
  useAppPreferencesStore.getState().closeCreateSheet();
  useSession.setState({ stage });
  await save(null);
}
export function auth<T = void>(route: string, body: unknown) {
  return apiRequest<T>('/api/v1/auth/' + route, { method: 'POST', body });
}
async function enter(completed: boolean, language: string, epoch: number) {
  if (epoch !== generation) return;
  if (language === 'tr' || language === 'en') await changeAppLanguage(language);
  if (epoch === generation) useSession.setState({ stage: completed ? 'member' : 'onboarding' });
}
export async function signIn(body: unknown, route: 'login' | 'apple' | 'google' = 'login') {
  const epoch = ++generation;
  const result = await auth<Session>(route, body);
  if (epoch !== generation) return;
  queryClient.clear();
  await save({ accessToken: result.accessToken, refreshToken: result.refreshToken });
  await enter(result.user.onboardingCompleted, result.user.preferredLanguage, epoch);
}
async function rotate(previous: Tokens, epoch: number) {
  try {
    const { accessToken, refreshToken } = await auth<Tokens>('refresh', {
      refreshToken: previous.refreshToken,
    });
    if (epoch !== generation) throw new Error('session.changed');
    await save({ accessToken, refreshToken });
    return { accessToken, refreshToken };
  } catch (error) {
    if (epoch === generation && error instanceof ApiError && [400, 401, 403].includes(error.status))
      await clearSession('expired');
    throw error;
  } finally {
    if (epoch === generation) flight = undefined;
  }
}
export async function account<T = void>(path = '', options: RequestOptions = {}): Promise<T> {
  const epoch = generation;
  const original = await read();
  if (!original || epoch !== generation) throw new Error('session.changed');
  const send = async (tokens: Tokens) => {
    if (epoch !== generation) throw new Error('session.changed');
    const value = await apiRequest<T>('/api/v1/users/' + pathOrMe(path), {
      ...options,
      headers: { ...options.headers, Authorization: 'Bearer ' + tokens.accessToken },
    });
    if (epoch !== generation) throw new Error('session.changed');
    return value;
  };
  try {
    return await send(original);
  } catch (error) {
    if (!(error instanceof ApiError) || error.status !== 401 || error.problem?.code) throw error;
    const latest = await read();
    if (!latest || epoch !== generation) throw error;
    const renewed =
      latest.accessToken !== original.accessToken
        ? latest
        : await (flight ??= rotate(original, epoch));
    return send(renewed);
  }
}
function pathOrMe(path: string) {
  return path.startsWith('@') ? path.slice(1) : 'me' + path;
}
export async function restore() {
  const epoch = generation;
  try {
    if (!(await read())) {
      useSession.setState({ stage: 'guest' });
      return;
    }
    const me = await account<{
      onboardingCompleted: boolean;
      settings: { preferredLanguage: string };
    }>();
    await enter(me.onboardingCompleted, me.settings.preferredLanguage, epoch);
  } catch {
    if (epoch === generation) useSession.setState({ stage: 'offline' });
  }
}
export async function logout(all = false) {
  try {
    await account();
    const tokens = await read();
    if (tokens)
      await apiRequest('/api/v1/auth/' + (all ? 'logout-all' : 'logout'), {
        method: 'POST',
        headers: { Authorization: 'Bearer ' + tokens.accessToken },
        body: { refreshToken: tokens.refreshToken },
      });
  } finally {
    await clearSession();
  }
}
