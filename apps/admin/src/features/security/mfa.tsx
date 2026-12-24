'use client';
import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { Choice } from '@/components/choice';
import { ConfirmAction } from '@/components/confirm-action';
import { PageHeading } from '@/components/page-heading';
import { Feedback } from '@/components/feedback';
import { DataState } from '@/components/data-state';
import { useResource } from '@/lib/api/use-resource';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
import { mfaSchema, mfaSetupSchema, recoveryCodesSchema } from '@/lib/contracts/platform';
export function Mfa() {
  const router = useRouter();
  const state = useResource('admin-auth/v1/mfa/', mfaSchema);
  const mutation = useMutation();
  const [setup, setSetup] = useState<{ sharedKey: string; expiresAt: string } | null>(null);
  const [codes, setCodes] = useState<string[] | null>(null);
  const [password, setPassword] = useState('');
  const [proof, setProof] = useState('');
  const [proofKind, setProofKind] = useState('code');
  const [ended, setEnded] = useState(false);
  async function action(kind: 'setup' | 'enable' | 'disable' | 'recovery-codes') {
    return mutation.run(async () => {
      const response = await write('admin-auth/v1/mfa/' + kind, 'POST', {
        currentPassword: password,
        ...(kind === 'setup' ? {} : { [kind === 'enable' ? 'code' : proofKind]: proof }),
      });
      setPassword('');
      setProof('');
      if (kind === 'setup') {
        const value = mfaSetupSchema.parse(await response.json());
        setSetup({ sharedKey: value.sharedKey, expiresAt: value.expiresAt });
      } else {
        setSetup(null);
        if (kind !== 'disable')
          setCodes(recoveryCodesSchema.parse(await response.json()).recoveryCodes);
        setEnded(true);
      }
    }, 'MFA işlemi tamamlandı.');
  }
  if (ended)
    return (
      <>
        <PageHeading
          title="MFA ayarlandı"
          description="Güvenlik değişikliği tüm yönetici oturumlarınızı kapattı."
        />
        {codes && (
          <LayerCard className="max-w-xl space-y-4 p-6">
            <h2 className="text-lg font-semibold">Kurtarma kodları</h2>
            <p>
              Bu kodlar yalnızca şimdi gösterilir. Her kod bir kez kullanılabilir. Güvenli parola
              kasanıza kaydedin; bu ekrandan ayrılınca tekrar görüntülenemez.
            </p>
            <ul data-testid="recovery-codes" className="space-y-2 font-mono text-sm">
              {codes.map((code) => (
                <li key={code}>{code}</li>
              ))}
            </ul>
          </LayerCard>
        )}
        <Button
          className="mt-6"
          variant="primary"
          onClick={() => {
            setCodes(null);
            router.replace('/login');
            router.refresh();
          }}
        >
          {codes ? 'Kodları kaydettim, girişe dön' : 'Girişe dön'}
        </Button>
      </>
    );
  return (
    <>
      <PageHeading
        title="İki adımlı doğrulama"
        description="Yalnız kendi yönetici hesabınızı yönetin. MFA isteğe bağlıdır; genel kullanıcı hesaplarından bağımsızdır."
      />
      <Feedback>{mutation.error}</Feedback>
      <Feedback success>{mutation.success}</Feedback>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <LayerCard className="max-w-xl space-y-5 p-6">
          <p>
            {state.data.enabled ? 'MFA etkin' : 'MFA kapalı'} · Kalan kurtarma kodu:{' '}
            {state.data.recoveryCodesLeft}
          </p>
          <Input
            label="Mevcut parola"
            type="password"
            autoComplete="current-password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            maxLength={128}
            disabled={mutation.busy}
          />
          {setup && (
            <div className="space-y-3">
              <h2 className="text-base font-semibold">Doğrulayıcı uygulamayı bağla</h2>
              <p>
                Doğrulayıcı uygulamanıza bu anahtarı elle ekleyin: TOTP, 6 basamak, 30 saniye, SHA1.
              </p>
              <p className="break-all font-mono" data-testid="mfa-shared-key">
                {setup.sharedKey}
              </p>
              <p className="text-sm text-kumo-subtle">
                Kurulum süresi: {new Date(setup.expiresAt).toLocaleString('tr-TR')}. Etkinleştirme
                için parolanızı yeniden girin.
              </p>
            </div>
          )}
          {(setup || state.data.enabled) && (
            <>
              {state.data.enabled && (
                <Choice
                  label="Doğrulama yöntemi"
                  value={proofKind}
                  onChange={(value) => {
                    setProofKind(value);
                    setProof('');
                  }}
                  options={[
                    { value: 'code', label: 'Doğrulayıcı kodu' },
                    { value: 'recoveryCode', label: 'Kurtarma kodu' },
                  ]}
                  disabled={mutation.busy}
                />
              )}
              <Input
                label={
                  proofKind === 'recoveryCode' && state.data.enabled
                    ? 'Kurtarma kodu'
                    : 'Doğrulayıcı kodu'
                }
                type="password"
                autoComplete="one-time-code"
                value={proof}
                onChange={(e) => setProof(e.target.value)}
                maxLength={32}
                disabled={mutation.busy}
              />
            </>
          )}
          {!state.data.enabled && !setup && (
            <Button
              variant="primary"
              disabled={mutation.busy || !password}
              onClick={() => action('setup')}
            >
              Kurulumu başlat
            </Button>
          )}
          {setup && (
            <>
              <ConfirmAction
                label="MFA etkinleştir"
                title="İki adımlı doğrulamayı etkinleştir"
                description="Tüm oturumlarınız kapanacak ve tek kullanımlık kurtarma kodları gösterilecek. Bu kodları güvenli bir yerde saklayın."
                disabled={mutation.busy || !password || !/^\d{6}$/.test(proof)}
                onConfirm={() => action('enable')}
              />
              <Button
                disabled={mutation.busy}
                onClick={() => {
                  setSetup(null);
                  setPassword('');
                  setProof('');
                }}
              >
                Kurulumdan vazgeç
              </Button>
            </>
          )}
          {state.data.enabled && (
            <div className="flex flex-wrap gap-3">
              <ConfirmAction
                label="Kodları yenile"
                title="Kurtarma kodlarını yenile"
                description="Eski kodlar geçersiz olacak, bütün oturumlarınız kapanacak. Yeni kodları kaydedin."
                disabled={mutation.busy || !password || !proof}
                onConfirm={() => action('recovery-codes')}
              />
              <ConfirmAction
                label="MFA kapat"
                title="İki adımlı doğrulamayı kapat"
                description="İkinci faktör koruması kaldırılacak ve bütün oturumlarınız kapanacak."
                destructive
                disabled={mutation.busy || !password || !proof}
                onConfirm={() => action('disable')}
              />
            </div>
          )}
        </LayerCard>
      )}
    </>
  );
}
