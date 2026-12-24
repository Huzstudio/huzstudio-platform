import type { ReactNode } from 'react';

export function AuthScreen({ children }: { children: ReactNode }) {
  return (
    <section className="flex h-fit w-full max-w-[360px] flex-col items-center gap-6">
      {children}
    </section>
  );
}
