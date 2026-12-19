import React, { useState } from 'react';
import { Platform, Switch, View } from 'react-native';
import { Controller, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useTranslation } from 'react-i18next';
import { AppButton, AppInput, AppText } from '@/components/ui';
import { ApiError } from '@/types/api';
import { schemas } from '../schemas/forms';

export function errorKey(e: unknown) {
  if (!(e instanceof ApiError)) return 'error';
  const code = e.problem?.code;
  if (code === 'auth.account_disabled') return 'disabled';
  if (code === 'auth.account_deleted') return 'deleted';
  if (code === 'auth.provider_unavailable') return 'provider';
  if (code?.includes('username')) return 'taken';
  if (code?.includes('token')) return 'badCode';
  return (
    (
      { 0: 'offline', 401: 'credentials', 403: 'denied', 429: 'limit', 400: 'invalid' } as Record<
        number,
        string
      >
    )[e.status] ?? 'error'
  );
}
export type Values = Record<string, string | boolean>;
type FormName = Exclude<keyof typeof schemas, 'username'>;
export function AccountForm({
  name,
  initial = {},
  submit,
  label,
  onUnverified,
  children,
}: {
  name: FormName;
  initial?: Values;
  submit: (data: Values) => Promise<void>;
  label?: string;
  onUnverified?: (email: string) => void;
  children?: React.ReactNode;
}) {
  const { t } = useTranslation();
  const schema = schemas[name];
  const [issue, setIssue] = useState('');
  const {
    control,
    handleSubmit,
    setError,
    formState: { isSubmitting },
  } = useForm<Values>({
    defaultValues: initial,
    resolver: zodResolver<Values, unknown, Values>(schema as import('zod').ZodType<Values, Values>),
  });
  return (
    <>
      {Object.keys(schema.shape).map((field) => {
        const toggle = [
          'acceptedPrivacyNotice',
          'acceptedTermsOfService',
          'marketingConsent',
        ].includes(field);
        const secret = /password|confirm$/i.test(field);
        const creatingPassword =
          field === 'confirm' ||
          field === 'newPassword' ||
          (name === 'register' && field === 'password');
        const title = t('account.' + field);
        return (
          <Controller
            key={field}
            name={field}
            control={control}
            defaultValue={toggle ? false : ''}
            render={({ field: { value, onBlur, onChange }, fieldState: { error } }) => {
              const message = error
                ? t('account.' + (error.type === 'server' ? error.message : 'invalid'))
                : undefined;
              return toggle ? (
                <View>
                  <View style={{ flexDirection: 'row', alignItems: 'center', gap: 12 }}>
                    <Switch
                      accessibilityLabel={title}
                      value={Boolean(value)}
                      onValueChange={onChange}
                    />
                    <AppText style={{ flex: 1 }}>{title}</AppText>
                  </View>
                  {message && <AppText tone="error">{message}</AppText>}
                </View>
              ) : (
                <AppInput
                  label={title}
                  accessibilityLabel={title}
                  autoCapitalize="none"
                  autoCorrect={false}
                  secureTextEntry={secret || field === 'token'}
                  testID={name + '-' + field}
                  {...(field === 'token'
                    ? { autoComplete: 'one-time-code' as const }
                    : Platform.OS === 'ios' && secret
                      ? {
                          textContentType: creatingPassword
                            ? ('newPassword' as const)
                            : ('password' as const),
                          passwordRules: creatingPassword
                            ? 'minlength: 8; maxlength: 128; required: upper; required: lower; required: digit;'
                            : undefined,
                        }
                      : {
                          autoComplete: creatingPassword
                            ? ('new-password' as const)
                            : secret
                              ? ('current-password' as const)
                              : field === 'email'
                                ? ('email' as const)
                                : field === 'emailOrUsername' || field === 'username'
                                  ? ('username' as const)
                                  : field === 'firstName'
                                    ? ('given-name' as const)
                                    : field === 'lastName'
                                      ? ('family-name' as const)
                                      : ('off' as const),
                        })}
                  returnKeyType="done"
                  keyboardType={field === 'email' ? 'email-address' : 'default'}
                  value={String(value ?? '')}
                  onBlur={onBlur}
                  onChangeText={onChange}
                  errorText={message}
                  helperText={
                    field === 'username'
                      ? t('account.handle')
                      : field === 'newPassword' || (name === 'register' && field === 'password')
                        ? t('account.weak')
                        : undefined
                  }
                />
              );
            }}
          />
        );
      })}
      {children}
      {!!issue && (
        <AppText accessibilityRole="alert" tone="error">
          {t('account.' + issue)}
        </AppText>
      )}
      <AppButton
        fullWidth
        loading={isSubmitting}
        label={t('account.' + (label ?? name))}
        onPress={handleSubmit(async (values) => {
          const data = { ...values };
          delete data.confirm;
          setIssue('');
          try {
            await submit(data);
          } catch (e) {
            if (e instanceof ApiError) {
              if (e.problem?.code === 'auth.email_not_verified' && onUnverified) {
                onUnverified(String(data.emailOrUsername));
                return;
              }
              for (const field of Object.keys(e.problem?.errors ?? {}))
                setError(field.charAt(0).toLowerCase() + field.slice(1), {
                  type: 'server',
                  message: 'invalid',
                });
              if (errorKey(e) === 'taken')
                setError('username', { type: 'server', message: 'taken' });
            }
            setIssue(errorKey(e));
          }
        })}
      />
    </>
  );
}
