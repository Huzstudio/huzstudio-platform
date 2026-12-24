import Link from 'next/link';
import { Icon, type IconName } from '@/components/ui/icon';
export function SettingsRow({
  title,
  description,
  href,
  icon,
  color = 'text-[var(--accent)]',
}: {
  title: string;
  description: string;
  href: string;
  icon: IconName;
  color?: string;
}) {
  return (
    <Link
      href={href}
      className="group flex min-h-28 items-center gap-5 rounded-3xl px-5 py-7 transition-colors hover:bg-[var(--surface)] sm:gap-8 sm:px-8"
    >
      <Icon name={icon} className={`shrink-0 ${color}`} />
      <div className="flex-1">
        <h2 className="text-lg font-semibold tracking-tight">{title}</h2>
        <p className="mt-2 text-sm leading-6 text-[var(--muted)]">{description}</p>
      </div>
      <Icon name="arrow" className="h-5 w-5 shrink-0 text-[var(--muted)]" />
    </Link>
  );
}
