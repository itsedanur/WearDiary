import { z } from 'zod';
const text = z.string().trim().min(1);
const password = z.string().min(8).max(128).regex(/[A-Z]/).regex(/[a-z]/).regex(/[0-9]/);
export const username = text
  .min(3)
  .max(30)
  .regex(/^[a-zA-Z0-9][a-zA-Z0-9._]*[a-zA-Z0-9]$/);
export const login = z.object({ emailOrUsername: text, password: z.string().min(1) });
export const register = z
  .object({
    email: z.email(),
    firstName: text.max(80),
    lastName: z.string().max(80).optional(),
    username,
    password,
    confirm: z.string(),
    acceptedTermsOfService: z.boolean().refine(Boolean),
    acceptedPrivacyNotice: z.boolean().refine(Boolean),
    marketingConsent: z.boolean().optional(),
  })
  .refine((v) => v.password === v.confirm, { path: ['confirm'] });
export const forgot = z.object({ email: z.email() });
export const verify = z.object({ token: text });
export const reset = z
  .object({ token: text, newPassword: password, confirm: z.string() })
  .refine((v) => v.newPassword === v.confirm, { path: ['confirm'] });
export const change = z
  .object({ currentPassword: z.string().min(1), newPassword: password, confirm: z.string() })
  .refine((v) => v.newPassword === v.confirm, { path: ['confirm'] });
export const deletion = z.object({
  currentPassword: z.string().min(1),
  confirmationText: z.literal('DELETE'),
});
export const edit = z.object({
  displayName: text.max(120),
  username,
  bio: z.string().max(500).optional(),
  city: z.string().max(100).optional(),
});
export const schemas = {
  setup: edit.omit({ city: true }),
  login,
  register,
  forgot,
  verify,
  reset,
  edit,
  change,
  deletion,
};
