import Image from 'next/image';
import { Google_Sans_Flex } from 'next/font/google';
import type { ButtonHTMLAttributes, ReactNode } from 'react';

const googleSansFlex = Google_Sans_Flex({
  adjustFontFallback: false,
  subsets: ['latin'],
  weight: '500',
});

type SocialButtonProps = Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'children'> & {
  variant: 'google' | 'apple';
  children: ReactNode;
};

export function SocialButton({
  variant,
  className,
  children,
  type = 'button',
  ...buttonProps
}: SocialButtonProps) {
  const isGoogle = variant === 'google';
  const logo = isGoogle ? '/brand/google-logo.svg' : '/brand/apple-logo.svg';
  const variantClasses = isGoogle
    ? `border border-[#D2D2D7] bg-white text-[14px] leading-[20px] font-medium text-[#1F1F1F] hover:bg-[#F8F9FA] ${googleSansFlex.className}`
    : 'bg-black text-[16px] leading-[23px] font-medium text-white hover:bg-[#1C1C1E]';

  return (
    <button
      {...buttonProps}
      className={`flex h-11 w-full cursor-pointer items-center justify-center gap-3 rounded-[12px] px-4 py-0 text-center ${variantClasses} ${className ?? ''}`}
      type={type}
    >
      <Image alt="" aria-hidden="true" height={20} src={logo} unoptimized width={20} />
      <span>{children}</span>
    </button>
  );
}
