import type { ReactNode } from 'react';

export function Description({ children, className }: { children: ReactNode; className?: string }) {
  return (
    <p
      className={`h-fit w-full text-center text-[15px] leading-[20px] font-normal tracking-normal text-[#6E6E73] ${className ?? ''}`}
    >
      {children}
    </p>
  );
}
