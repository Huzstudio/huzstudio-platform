'use client';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { PageHeading } from '@/components/page-heading';
import { Feedback } from '@/components/feedback';
import { ConfirmAction } from '@/components/confirm-action';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
import type { PublicUserDetail } from '@/lib/contracts/platform';
import { LocationFields } from './location-fields';
export function UserEditor({
  user,
  etag,
  reload,
  editable,
  canReadLocations,
}: {
  user: PublicUserDetail;
  etag: string;
  reload: () => void;
  editable: boolean;
  canReadLocations: boolean;
}) {
  const mutation = useMutation();
  const path = 'admin/v1/users/' + user.id;
  async function save(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    await mutation.run(async () => {
      await write(
        path + '/profile',
        'PUT',
        Object.fromEntries(
          [
            'firstName',
            'lastName',
            'birthDate',
            'countryId',
            'administrativeAreaId',
            'administrativeDistrictId',
            'phoneNumber',
          ].map((key) => {
            const value = form.get(key);
            return [
              key,
              value === null || value === '' ? null : key.endsWith('Id') ? Number(value) : value,
            ];
          }),
        ),
        etag,
      );
      reload();
    });
  }
  return (
    <>
      <PageHeading
        title="Kullanıcı ayrıntısı"
        description="Genel kullanıcı hesabı; yönetici kimliği ve izinlerinden bağımsızdır."
        action={<Button onClick={reload}>Yenile</Button>}
      />
      <Feedback>{mutation.error}</Feedback>
      <Feedback success>{mutation.success}</Feedback>
      <LayerCard className="mb-6 space-y-3 p-6">
        <p>{user.email}</p>
        <p>
          {user.emailConfirmed ? 'E-posta doğrulandı' : 'E-posta doğrulanmadı'} ·{' '}
          {user.disabled ? 'Erişim kapalı' : 'Erişim açık'}
        </p>
        <p className="break-all text-sm text-kumo-subtle">{user.id}</p>
        {editable && (
          <div className="flex flex-wrap gap-3">
            <ConfirmAction
              label={user.disabled ? 'Erişimi aç' : 'Erişimi kapat'}
              title="Kullanıcı erişimini değiştir"
              description="Bütün kullanıcı oturumları ve uygulama yetkilendirmeleri iptal edilir. Erişimi yeniden açmak otomatik oturum oluşturmaz."
              disabled={mutation.busy}
              destructive={!user.disabled}
              onConfirm={() =>
                mutation.run(async () => {
                  await write(path + '/status', 'PUT', { disabled: !user.disabled }, etag);
                  reload();
                })
              }
            />
            <ConfirmAction
              label="Tüm oturumları kapat"
              title="Kullanıcının oturumlarını kapat"
              description="Kullanıcının tüm Huzstudio oturumları ve uygulama yetkilendirmeleri iptal edilecek."
              disabled={mutation.busy}
              destructive
              onConfirm={() =>
                mutation.run(async () => {
                  await write(path + '/sessions/revoke', 'POST', undefined, etag);
                  reload();
                })
              }
            />
          </div>
        )}
      </LayerCard>
      {user.profile ? (
        <LayerCard className="max-w-3xl p-6">
          <form onSubmit={save} className="space-y-5">
            <h2 className="text-lg font-semibold">Ortak profil</h2>
            <fieldset disabled={!editable || mutation.busy} className="grid gap-5 sm:grid-cols-2">
              <Input
                name="firstName"
                label="İsim"
                defaultValue={user.profile.firstName}
                required
                maxLength={100}
              />
              <Input
                name="lastName"
                label="Soyisim"
                defaultValue={user.profile.lastName}
                required
                maxLength={100}
              />
              <Input
                name="birthDate"
                label="Doğum tarihi"
                type="date"
                min="1900-01-01"
                max={new Date().toISOString().slice(0, 10)}
                defaultValue={user.profile.birthDate ?? ''}
              />
              <LocationFields
                countryId={user.profile.countryId}
                administrativeAreaId={user.profile.administrativeAreaId}
                administrativeDistrictId={user.profile.administrativeDistrictId}
                canReadLocations={canReadLocations}
              />
              <Input
                name="phoneNumber"
                label="Telefon"
                type="tel"
                pattern="\+[1-9][0-9]{7,14}"
                description="Uluslararası biçim: +905551234567"
                defaultValue={user.profile.phoneNumber ?? ''}
              />
            </fieldset>
            {user.legacyLocationNeedsReview && (
              <p role="status" className="text-sm text-kumo-subtle">
                Bu profilin eski serbest metin lokasyon bilgisi ortak kataloğa bağlanmamış. Ortak
                katalogdan yeni bir lokasyon seçtiğinizde eski değerlerin yerini alır.
              </p>
            )}
            {editable && (
              <Button type="submit" variant="primary" disabled={mutation.busy}>
                Profili kaydet
              </Button>
            )}
          </form>
        </LayerCard>
      ) : (
        <p>Profil henüz oluşturulmamış. Yönetimden oluşturulamaz.</p>
      )}
      <p className="mt-6 text-sm text-kumo-subtle">
        E-posta, parola, MFA ve doğrulama durumu bu ekrandan değiştirilemez. Kalıcı silme işlemi
        henüz desteklenmiyor.
      </p>
    </>
  );
}
