import Link from 'next/link';
import type { ComponentProps } from 'react';

type InputLinkProps = ComponentProps<typeof Link>;

export function InputLink({ className, ...linkProps }: InputLinkProps) {
  return (
    <Link
      {...linkProps}
      className={`block h-fit w-full text-right text-[13px] leading-[18px] font-normal text-[#F74D16] ${className ?? ''}`}
    />
  );
}
