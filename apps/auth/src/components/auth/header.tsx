import type { ReactNode } from 'react';

export function Header({ children }: { children: ReactNode }) {
  return (
    <header className="flex h-fit w-full items-center justify-center text-center">
      <h1 className="w-full text-[34px] leading-[40px] font-semibold tracking-[-0.01em] text-[#1D1D1F]">
        {children}
      </h1>
    </header>
  );
}
