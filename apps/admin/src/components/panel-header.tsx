'use client';
import Link from 'next/link';
import { Sidebar, useSidebar } from '@cloudflare/kumo/components/sidebar';
import { ThemeOptions } from './theme-options';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { DropdownMenu } from '@cloudflare/kumo/components/dropdown';
import {
  UserCircleIcon,
  SignOutIcon,
  DevicesIcon,
  ShieldCheckIcon,
  PaintBrushIcon,
  CaretUpDownIcon,
} from '@phosphor-icons/react';
import { useSession } from './panel-shell';
import { Feedback } from './feedback';
import { message, write } from '@/lib/api/client';
export function PanelHeader() {
  const session = useSession();
  const { isMobile, state } = useSidebar();
  const router = useRouter();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function logout() {
    setBusy(true);
    try {
      await write('admin-auth/v1/sessions', 'DELETE');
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
      <header className="flex h-14 shrink-0 items-center justify-between border-b border-kumo-line bg-kumo-canvas">
        <div
          className="flex h-full min-w-0 flex-1 items-center gap-4 px-4 sm:flex-none sm:shrink-0 sm:border-r sm:border-kumo-line"
          style={
            isMobile
              ? undefined
              : {
                  width:
                    state === 'collapsed' ? 'var(--sidebar-width-icon)' : 'var(--sidebar-width)',
                }
          }
        >
          <Link href="/" className="shrink-0" aria-label="Huzstudio ana sayfa" title="Huzstudio">
            <span aria-hidden="true" className="huzstudio-logo-mark block size-8 shrink-0" />
          </Link>
          {(isMobile || state !== 'collapsed') && (
            <>
              <span
                className="min-w-0 flex-1 truncate text-sm"
                title={session.administrator.email ?? 'Huzstudio hesabı'}
              >
                {session.administrator.email ?? 'Huzstudio hesabı'}
              </span>
              <CaretUpDownIcon size={14} className="shrink-0 text-kumo-subtle" aria-hidden="true" />
            </>
          )}
        </div>
        <div className="flex shrink-0 items-center gap-2 px-4">
          <div className="sm:hidden">
            <Sidebar.Trigger aria-label="Gezinme menüsünü aç" />
          </div>
          <DropdownMenu>
            <DropdownMenu.Trigger
              render={<Button variant="ghost" aria-label="Hesap menüsü" className="gap-2" />}
            >
              <UserCircleIcon size={22} />
              <span className="sr-only">Hesabım</span>
            </DropdownMenu.Trigger>
            <DropdownMenu.Content align="end" className="max-w-[calc(100vw-2rem)]">
              <DropdownMenu.Group>
                <DropdownMenu.Label className="truncate">
                  {session.administrator.email}
                </DropdownMenu.Label>
                <DropdownMenu.Label>
                  {session.administrator.isRoot ? 'Süper admin' : 'Yönetici'}
                </DropdownMenu.Label>
              </DropdownMenu.Group>
              <DropdownMenu.Separator />
              <DropdownMenu.LinkItem href="/sessions" icon={DevicesIcon}>
                Oturumlarım
              </DropdownMenu.LinkItem>
              <DropdownMenu.LinkItem href="/security" icon={ShieldCheckIcon}>
                İki adımlı doğrulama
              </DropdownMenu.LinkItem>
              <DropdownMenu.Sub>
                <DropdownMenu.SubTrigger icon={PaintBrushIcon}>Görünüm</DropdownMenu.SubTrigger>
                <DropdownMenu.SubContent>
                  <ThemeOptions />
                </DropdownMenu.SubContent>
              </DropdownMenu.Sub>
              <DropdownMenu.Separator />
              <DropdownMenu.Item icon={SignOutIcon} disabled={busy} onClick={logout}>
                Çıkış yap
              </DropdownMenu.Item>
            </DropdownMenu.Content>
          </DropdownMenu>
        </div>
      </header>
      {error && <Feedback>{error}</Feedback>}
    </>
  );
}
