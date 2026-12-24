'use client';
import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { z } from 'zod';
import { Badge } from '@cloudflare/kumo/components/badge';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { PageHeading } from '@/components/page-heading';
import { Feedback } from '@/components/feedback';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { sessionSchema } from '@/lib/contracts/admin';
import { write, message } from '@/lib/api/client';
const schema = z.array(sessionSchema);
export function Sessions() {
  const session = useSession();
  const router = useRouter();
  const state = useResource('admin-auth/v1/sessions', schema);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  async function revoke(id: string) {
    setBusy(true);
    setError('');
    try {
      await write('admin-auth/v1/sessions/' + id, 'DELETE');
      if (id === session.sessionId) {
        router.replace('/login');
        router.refresh();
      } else state.reload();
    } catch (error) {
      setError(message(error));
    } finally {
      setBusy(false);
    }
  }
  async function password(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    setBusy(true);
    setError('');
    try {
      await write('admin-auth/v1/password-changes', 'POST', {
        currentPassword: data.get('currentPassword'),
        newPassword: data.get('newPassword'),
      });
      router.replace('/login');
      router.refresh();
    } catch (error) {
      setError(message(error));
    } finally {
      setBusy(false);
    }
  }
  return (
    <>
      <PageHeading
        title="Oturumlarım"
        description="Kendi yönetici oturumlarınızı inceleyin ve erişimi kapatın. Boşta kalan oturumlar 15 dakika sonra sona erer."
      />
      <Feedback>{error}</Feedback>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={state.data}
          rowKey={(row) => row.id}
          columns={[
            {
              label: 'Oturum',
              render: (row) =>
                row.id === session.sessionId ? (
                  <Badge variant="info">Bu oturum</Badge>
                ) : (
                  <span className="font-mono text-xs">{row.id.slice(0, 8)}</span>
                ),
            },
            {
              label: 'Başlangıç',
              render: (row) => new Date(row.createdAt).toLocaleString('tr-TR'),
            },
            {
              label: 'Son etkinlik',
              render: (row) => new Date(row.lastSeenAt).toLocaleString('tr-TR'),
            },
            {
              label: 'İşlem',
              render: (row) => (
                <Button
                  variant="secondary-destructive"
                  disabled={busy}
                  onClick={() => revoke(row.id)}
                >
                  Oturumu kapat
                </Button>
              ),
            },
          ]}
        />
      )}
      <form
        onSubmit={password}
        className="mt-8 max-w-xl space-y-5 rounded-lg bg-kumo-base p-6 ring ring-kumo-line"
      >
        <h2 className="text-lg font-semibold">Parolayı değiştir</h2>
        <p className="text-sm text-kumo-subtle">
          Değişiklikten sonra tüm yönetici oturumlarınız kapanır.
        </p>
        <Input
          label="Mevcut parola"
          name="currentPassword"
          type="password"
          autoComplete="current-password"
          required
          minLength={15}
          maxLength={128}
        />
        <Input
          label="Yeni parola"
          name="newPassword"
          type="password"
          autoComplete="new-password"
          required
          minLength={15}
          maxLength={128}
        />
        <Button type="submit" variant="primary" disabled={busy}>
          Parolayı değiştir
        </Button>
      </form>
    </>
  );
}
