'use client';
import { Breadcrumbs } from '@cloudflare/kumo/components/breadcrumbs';
import { Sidebar, useSidebar } from '@cloudflare/kumo/components/sidebar';
import { PageHeader } from './kumo/page-header/page-header';
export function PageHeading({
  title,
  description,
  action,
}: {
  title: string;
  description: string;
  action?: React.ReactNode;
}) {
  const { isMobile } = useSidebar();
  return (
    <PageHeader
      className="mb-6"
      breadcrumbs={
        <div className="flex min-h-10 items-center gap-2 pb-3">
          {isMobile && <Sidebar.Trigger aria-label="Menüyü aç" />}
          <Breadcrumbs>
            <Breadcrumbs.Link href="/">Huzstudio hesabı</Breadcrumbs.Link>
            <Breadcrumbs.Separator />
            <Breadcrumbs.Current>{title}</Breadcrumbs.Current>
          </Breadcrumbs>
        </div>
      }
      title={title}
      description={description}
    >
      {action}
    </PageHeader>
  );
}
