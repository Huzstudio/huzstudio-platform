import type { ReactNode } from 'react';

export function FormFields({ children, className }: { children: ReactNode; className?: string }) {
  return <div className={`flex h-fit w-full flex-col gap-4 ${className ?? ''}`}>{children}</div>;
}
