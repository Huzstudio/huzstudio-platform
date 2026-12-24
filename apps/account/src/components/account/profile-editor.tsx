'use client';
import { useTranslations } from '@huzstudio/i18n/react';

import { useState, type FormEvent } from 'react';
import type { ProfileSnapshot } from '@/lib/account/types';
import { accountFetch } from '@/lib/account/client';
import { Field } from '@/components/ui/field';
import { Button } from '@/components/ui/button';
import { Notice } from '@/components/ui/notice';
import { LocationFields, type LocationSelection } from './location-fields';
import { PhotoEditor } from './photo-editor';
export function ProfileEditor({ initial }: { initial: ProfileSnapshot }) {
  const t = useTranslations();
  const [snapshot, setSnapshot] = useState(initial);
  const [location, setLocation] = useState<LocationSelection>({
    countryId: initial.profile.countryId,
    administrativeAreaId: initial.profile.administrativeAreaId,
    administrativeDistrictId: initial.profile.administrativeDistrictId,
  });
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  async function refresh() {
    const response = await accountFetch('profile');
    setSnapshot({ profile: await response.json(), etag: response.headers.get('etag')! });
  }
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    setBusy(true);
    setError('');
    setSuccess('');
    try {
      await accountFetch(
        'profile',
        'PUT',
        {
          ...location,
          firstName: data.get('firstName'),
          lastName: data.get('lastName'),
          birthDate: data.get('birthDate') || null,
          phoneNumber: data.get('phoneNumber') || null,
        },
        snapshot.etag,
      );
      await refresh();
      setSuccess(t('Profil bilgileriniz kaydedildi.'));
    } catch (error) {
      setError(error instanceof Error ? error.message : t('Profil kaydedilemedi.'));
    } finally {
      setBusy(false);
    }
  }
  const { profile, etag } = snapshot;
  return (
    <div className="max-w-[760px]">
      <PhotoEditor
        hasPhoto={profile.hasPhoto}
        initials={(profile.firstName[0] ?? '') + (profile.lastName[0] ?? '')}
        etag={etag}
        onSaved={refresh}
      />
      <h2 className="mb-6 text-lg font-semibold">{t('Profil ve kişisel bilgiler')}</h2>
      <form onSubmit={submit} className="flex flex-col gap-6">
        <Field
          id="first-name"
          label={t('Ad')}
          name="firstName"
          defaultValue={profile.firstName}
          autoComplete="given-name"
          required
          maxLength={100}
        />
        <Field
          id="last-name"
          label={t('Soyad')}
          name="lastName"
          defaultValue={profile.lastName}
          autoComplete="family-name"
          required
          maxLength={100}
        />
        <div className="grid gap-6 sm:grid-cols-2">
          <Field
            id="birth-date"
            label={t('Doğum tarihi')}
            name="birthDate"
            type="date"
            defaultValue={profile.birthDate ?? ''}
            min="1900-01-01"
            max={new Date().toISOString().slice(0, 10)}
            autoComplete="bday"
          />
          <Field
            id="phone"
            label={t('Telefon numarası')}
            name="phoneNumber"
            type="tel"
            defaultValue={profile.phoneNumber ?? ''}
            placeholder="+905551234567"
            pattern="\+[1-9][0-9]{7,14}"
            autoComplete="tel"
            hint={t('Ülke koduyla birlikte. Telefon doğrulaması yapılmaz.')}
          />
        </div>
        <LocationFields value={location} onChange={setLocation} />
        <Button disabled={busy}>{busy ? t('Kaydediliyor…') : t('Profili kaydet')}</Button>
        <Notice error={error} success={success} />
      </form>
    </div>
  );
}
