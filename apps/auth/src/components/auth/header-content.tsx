import type { ReactNode } from 'react';
import { Description } from '@/components/auth/description';
import { Header } from '@/components/auth/header';

export function HeaderContent({
  title,
  description,
  className,
  descriptionClassName,
}: {
  title: ReactNode;
  description: ReactNode;
  className?: string;
  descriptionClassName?: string;
}) {
  return (
    <div className={`flex h-fit w-full flex-col items-center gap-2 break-words ${className ?? ''}`}>
      <Header>{title}</Header>
      <Description className={descriptionClassName}>{description}</Description>
    </div>
  );
}
