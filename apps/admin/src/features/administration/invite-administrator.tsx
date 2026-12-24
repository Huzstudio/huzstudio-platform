'use client';
import { useState } from 'react';
import Link from 'next/link';
import { z } from 'zod';
import { Input } from '@cloudflare/kumo/components/input';
import { Button } from '@cloudflare/kumo/components/button';
import { PageHeading } from '@/components/page-heading';
import { Feedback } from '@/components/feedback';
import { RolePicker } from './role-picker';
import { pageSchema, roleSchema } from '@/lib/contracts/admin';
import { read, write, message } from '@/lib/api/client';
import type { Role } from '@/lib/contracts/admin';
import { useSession } from '@/components/panel-shell';
import { useEffect } from 'react';
export function InviteAdministrator() {
  const session = useSession();
  const [roles, setRoles] = useState<Role[] | null>(null);
  const [selected, setSelected] = useState<string[]>([]);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState(false);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    let active = true;
    async function load() {
      try {
        const values: Role[] = [];
        let cursor: string | null = null;
        do {
          const page: { items: Role[]; nextCursor: string | null } = await read(
            'admin/v1/roles?pageSize=100' + (cursor ? '&cursor=' + encodeURIComponent(cursor) : ''),
            pageSchema(roleSchema),
          );
          values.push(...page.items);
          cursor = page.nextCursor;
        } while (cursor && values.length < 1000);
        if (active)
          setRoles(
            values.filter((role) =>
              role.permissions.every((permission) => session.permissions.includes(permission)),
            ),
          );
      } catch (error) {
        if (active) setError(message(error));
      }
    }
    void load();
    return () => {
      active = false;
    };
  }, [session.permissions]);
  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const form = event.currentTarget;
    setBusy(true);
    setError('');
    setSuccess(false);
    try {
      const response = await write('admin/v1/administrators', 'POST', {
        email: data.get('email'),
        firstName: data.get('firstName'),
        lastName: data.get('lastName'),
        roleIds: selected,
      });
      z.object({ id: z.string() }).parse(await response.json());
      form.reset();
      setSelected([]);
      setSuccess(true);
    } catch (error) {
      setError(message(error));
    } finally {
      setBusy(false);
    }
  }
  return (
    <>
      <PageHeading
        title="Yönetici davet et"
        description="Yeni yöneticiye bir davet gönderilir. Parolasını daveti kabul ederken kendisi belirler."
      />
      <form
        onSubmit={submit}
        className="max-w-2xl space-y-6 rounded-lg bg-kumo-base p-6 ring ring-kumo-line"
      >
        <div className="grid gap-4 sm:grid-cols-2">
          <Input label="Ad" name="firstName" required maxLength={100} />
          <Input label="Soyad" name="lastName" required maxLength={100} />
        </div>
        <Input label="E-posta adresi" name="email" type="email" required maxLength={254} />
        <RolePicker
          roles={roles ?? []}
          selected={selected}
          setSelected={setSelected}
          disabled={busy}
        />
        <Feedback>{error}</Feedback>
        <Feedback success>
          {success ? 'Davet oluşturuldu. Yönetici e-posta mesajıyla devam edebilir.' : ''}
        </Feedback>
        <div className="flex items-center gap-4">
          <Button type="submit" variant="primary" disabled={busy || !roles}>
            {busy ? 'Gönderiliyor…' : 'Davet gönder'}
          </Button>
          <Link href="/administrators" className="text-kumo-subtle">
            Listeye dön
          </Link>
        </div>
      </form>
    </>
  );
}
