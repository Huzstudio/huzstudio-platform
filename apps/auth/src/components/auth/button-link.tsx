import NextLink from 'next/link';
import type { ComponentProps } from 'react';
import { buttonClassName } from '@/components/auth/button';

type ButtonLinkProps = ComponentProps<typeof NextLink>;

export function ButtonLink({ className, ...linkProps }: ButtonLinkProps) {
  return <NextLink {...linkProps} className={`${buttonClassName} ${className ?? ''}`} />;
}
