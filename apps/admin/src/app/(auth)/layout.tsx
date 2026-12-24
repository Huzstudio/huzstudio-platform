import Link from 'next/link';
import { ThemeMenu } from '@/components/theme-menu';
import { CubeIcon } from '@phosphor-icons/react/dist/ssr';
export default function AuthLayout({ children }: { children: React.ReactNode }) {
  return (
    <div className="flex min-h-svh flex-col bg-kumo-base">
      <header className="flex h-16 shrink-0 items-center justify-between border-b border-kumo-line px-6">
        <Link href="/login" className="flex items-center gap-2 text-lg font-semibold">
          <CubeIcon size={30} weight="duotone" className="text-kumo-brand" />
          Huzstudio
        </Link>
        <ThemeMenu />
      </header>
      <main className="mx-auto flex w-full max-w-md flex-1 flex-col justify-center px-6 py-12">
        <div className="w-full">{children}</div>
        <p className="mt-8 border-t border-kumo-line pt-5 text-sm leading-6 text-kumo-subtle">
          Yalnızca yetkili Huzstudio yöneticileri giriş yapabilir.
        </p>
      </main>
      <footer className="border-t border-kumo-line px-6 py-5 text-center text-sm text-kumo-subtle">
        Huzstudio merkezi yönetim
      </footer>
    </div>
  );
}
