'use client';
import { useState } from 'react';
import { usePathname } from 'next/navigation';
import { Sidebar, useSidebar } from '@cloudflare/kumo/components/sidebar';
import { Input } from '@cloudflare/kumo/components/input';
import { MagnifyingGlassIcon } from '@phosphor-icons/react';
import { useSession } from './panel-shell';
import { navigationGroups } from './panel-navigation-items';
export function PanelNavigation() {
  const session = useSession();
  const path = usePathname();
  const [search, setSearch] = useState('');
  const { isMobile, setOpenMobile, state } = useSidebar();
  return (
    <Sidebar
      aria-label="Yönetim gezinmesi"
      className="[--sidebar-bg:var(--color-kumo-canvas)]"
      contentClassName="group-data-[state=collapsed]/sidebar:top-14"
    >
      <Sidebar.Content>
        <nav aria-label="Ana gezinme">
          {state !== 'collapsed' && (
            <div className="px-3 pt-3 pb-1">
              <Input
                aria-label="Menüde ara"
                placeholder="Hızlı arama…"
                value={search}
                onChange={(event) => setSearch(event.target.value)}
                className="w-full"
              />
            </div>
          )}
          {navigationGroups.map((group) => {
            const items = group.items.filter(
              (item) =>
                (!item.permission || session.permissions.includes(item.permission)) &&
                item.title.toLocaleLowerCase('tr').includes(search.toLocaleLowerCase('tr')),
            );
            return items.length ? (
              <Sidebar.Group key={group.title}>
                <Sidebar.GroupLabel>{group.title}</Sidebar.GroupLabel>
                <Sidebar.Menu>
                  {items.map(({ href, title, icon }) => (
                    <Sidebar.MenuButton
                      className="font-normal"
                      tooltip={title}
                      key={href}
                      href={href}
                      icon={icon}
                      active={href === '/' ? path === '/' : path.startsWith(href)}
                      onClick={() => {
                        if (isMobile) setOpenMobile(false);
                      }}
                    >
                      {title}
                    </Sidebar.MenuButton>
                  ))}
                </Sidebar.Menu>
              </Sidebar.Group>
            ) : null;
          })}
          {search &&
            !navigationGroups.some((group) =>
              group.items.some(
                (item) =>
                  (!item.permission || session.permissions.includes(item.permission)) &&
                  item.title.toLocaleLowerCase('tr').includes(search.toLocaleLowerCase('tr')),
              ),
            ) && (
              <p role="status" className="px-4 py-6 text-sm text-kumo-subtle">
                <MagnifyingGlassIcon size={18} className="mb-2" />
                Eşleşen sayfa bulunamadı.
              </p>
            )}
        </nav>
      </Sidebar.Content>
      <Sidebar.Footer>
        <Sidebar.Trigger aria-label="Kenar çubuğunu daralt veya genişlet" />
      </Sidebar.Footer>
    </Sidebar>
  );
}
