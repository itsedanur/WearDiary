import { useQuery } from '@tanstack/react-query';
import * as ImagePicker from 'expo-image-picker';
import { Platform } from 'react-native';
import { account } from '@/features/auth/api/session';
import { queryClient } from '@/lib/queryClient';
import { ApiError } from '@/types/api';

export type Privacy = Record<string, number>;
export type Profile = {
  hasPassword: boolean;
  username: string;
  displayName: string;
  bio: string | null;
  city: string | null;
  avatarThumbnailUrl: string | null;
  privacy: Privacy;
  stylePreferences: string[];
  usageGoals: string[];
  createdAtUtc: string;
  settings: { preferredLanguage: string; timezoneId: string };
};
export function useProfile() {
  return useQuery({ queryKey: ['me'], queryFn: () => account<Profile>() });
}
export async function refreshMe() {
  await queryClient.invalidateQueries({ queryKey: ['me'] });
}
export async function choosePhoto() {
  if (Platform.OS !== 'web' && !(await ImagePicker.requestMediaLibraryPermissionsAsync()).granted)
    throw new Error('permission');
  const result = await ImagePicker.launchImageLibraryAsync({
    mediaTypes: ['images'],
    allowsEditing: true,
    aspect: [1, 1],
    quality: 0.9,
  });
  if (result.canceled) return;
  const asset = result.assets[0];
  if (!asset) return;
  const blob = asset.file ?? (await (await fetch(asset.uri)).blob());
  if (blob.size > 5242880 || !['image/png', 'image/jpeg'].includes(blob.type))
    throw new Error('upload');
  await account('/avatar', { method: 'POST', headers: { 'Content-Type': blob.type }, body: blob });
  await refreshMe();
}
export async function thumbnail(path: string) {
  if (!path.startsWith('/api/v1/users/')) throw new Error('upload');
  const blob = await account<Blob>('@' + path.slice('/api/v1/users/'.length), { binary: true });
  return new Promise<string>((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result));
    reader.onerror = () => reject(new ApiError({ status: 0, code: 'UNKNOWN', message: 'upload' }));
    reader.readAsDataURL(blob);
  });
}
