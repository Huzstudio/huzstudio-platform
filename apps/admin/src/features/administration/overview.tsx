'use client';
import Link from 'next/link';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { Table } from '@cloudflare/kumo/components/table';
import { ArrowRightIcon } from '@phosphor-icons/react';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { overviewSchema } from '@/lib/contracts/admin';
export function Overview() {
  const session = useSession();
  const state = useResource('admin/v1/overview', overviewSchema);
  if (!state.data)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  const stats = [
    ['Yönetici hesapları', state.data.administrators],
    ['Tanımlı roller', state.data.roles],
    ['Bekleyen davetler', state.data.pendingInvitations],
    ['Etkin yönetici oturumları', state.data.activeSessions],
  ] as const;
  const links = [
    {
      href: '/organizations',
      title: 'Organizasyonlar',
      description: 'İşletme üyeliklerini ve ürün erişimlerini yönetin.',
      permission: 'platform.organizations.read',
    },
    {
      href: '/products',
      title: 'Ürün kataloğu',
      description: 'Ürün tanımlarını ve erişim durumlarını yönetin.',
      permission: 'platform.products.read',
    },
    {
      href: '/operations',
      title: 'Operasyon',
      description: 'Servis metriklerini ve operasyon kayıtlarını inceleyin.',
      permission: 'platform.operations.read',
    },
    {
      href: '/users',
      title: 'Genel kullanıcılar',
      description: 'Huzstudio hesabına sahip kullanıcıları görüntüleyin.',
      permission: 'platform.users.read',
    },
    {
      href: '/administrators',
      title: 'Yöneticiler',
      description: 'Yönetici davetlerini, hesap erişimini ve rol atamalarını yönetin.',
      permission: 'administration.administrators.read',
    },
    {
      href: '/roles',
      title: 'Roller ve izinler',
      description: 'Yerleşik rolleri inceleyin ve özel yönetim rolleri oluşturun.',
      permission: 'administration.roles.read',
    },
    {
      href: '/capabilities',
      title: 'Platform yetenekleri',
      description: 'Kullanılabilir API ve yönetim kapsamını inceleyin.',
      permission: 'administration.overview.read',
    },
  ].filter((link) => session.permissions.includes(link.permission));
  return (
    <>
      <PageHeading
        title="Genel bakış"
        description="Huzstudio hesabınızın yönetim özeti ve kaynakları."
      />
      <LayerCard>
        <LayerCard.Secondary>
          <h2 className="text-base font-semibold">Hesap özeti</h2>
        </LayerCard.Secondary>
        <LayerCard.Primary>
          <dl className="grid divide-y divide-kumo-line sm:grid-cols-2 sm:divide-y-0 xl:grid-cols-4">
            {stats.map(([label, value]) => (
              <div key={label} className="p-5">
                <dt className="text-sm text-kumo-subtle">{label}</dt>
                <dd className="mt-2 text-2xl font-semibold tabular-nums">{value}</dd>
              </div>
            ))}
          </dl>
        </LayerCard.Primary>
      </LayerCard>
      <div className="mt-6 grid gap-6 xl:grid-cols-[minmax(0,1fr)_280px]">
        <LayerCard>
          <LayerCard.Secondary>
            <h2 className="text-base font-semibold">Hesap kaynakları</h2>
          </LayerCard.Secondary>
          <LayerCard.Primary>
            <Table className="w-full">
              <Table.Header>
                <Table.Row>
                  <Table.Head>Kaynak</Table.Head>
                  <Table.Head>Açıklama</Table.Head>
                  <Table.Head>
                    <span className="sr-only">Aç</span>
                  </Table.Head>
                </Table.Row>
              </Table.Header>
              <Table.Body>
                {links.map((link) => (
                  <Table.Row key={link.href}>
                    <Table.Cell>
                      <Link href={link.href} className="font-medium text-kumo-link">
                        {link.title}
                      </Link>
                    </Table.Cell>
                    <Table.Cell className="text-kumo-subtle">{link.description}</Table.Cell>
                    <Table.Cell>
                      <Link
                        href={link.href}
                        aria-label={link.title + ' sayfasını aç'}
                        className="text-kumo-link"
                      >
                        <ArrowRightIcon size={16} />
                      </Link>
                    </Table.Cell>
                  </Table.Row>
                ))}
              </Table.Body>
            </Table>
          </LayerCard.Primary>
        </LayerCard>
        <aside className="space-y-6">
          <section>
            <h2 className="border-b border-kumo-line pb-3 text-base font-semibold">
              Hesap ayrıntıları
            </h2>
            <dl className="space-y-4 py-4">
              <div>
                <dt className="text-sm text-kumo-subtle">Hesap</dt>
                <dd className="mt-1">Huzstudio</dd>
              </div>
              <div>
                <dt className="text-sm text-kumo-subtle">Erişim düzeyi</dt>
                <dd className="mt-1">
                  {session.administrator.isRoot ? 'Süper admin' : 'Yönetici'}
                </dd>
              </div>
              <div>
                <dt className="text-sm text-kumo-subtle">Devre dışı yönetici</dt>
                <dd className="mt-1 tabular-nums">{state.data.disabledAdministrators}</dd>
              </div>
            </dl>
          </section>
          <section>
            <h2 className="border-b border-kumo-line pb-3 text-base font-semibold">
              Hesap güvenliği
            </h2>
            <p className="py-4 text-sm leading-6 text-kumo-subtle">
              Etkin oturumlarınızı inceleyin ve yönetici parolanızı güncelleyin.
            </p>
            <Link href="/sessions" className="text-sm text-kumo-link">
              Oturumlarımı yönet →
            </Link>
          </section>
        </aside>
      </div>
    </>
  );
}
