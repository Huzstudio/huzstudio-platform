'use client';
import { forwardRef, type AnchorHTMLAttributes } from 'react';
import Link from 'next/link';
export const RouterLink = forwardRef<HTMLAnchorElement, AnchorHTMLAttributes<HTMLAnchorElement>>(
  function RouterLink({ href, ...props }, ref) {
    return <Link ref={ref} href={href ?? '/'} {...props} />;
  },
);
