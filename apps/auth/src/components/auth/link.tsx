import NextLink from 'next/link';
import type { ComponentProps } from 'react';

type LinkProps = ComponentProps<typeof NextLink>;

export function Link({ className, ...linkProps }: LinkProps) {
  return (
    <NextLink
      {...linkProps}
      className={`text-[14px] leading-[20px] font-medium text-[#F74D16] ${className ?? ''}`}
    />
  );
}
