import type { ButtonHTMLAttributes } from 'react';

type ButtonProps = ButtonHTMLAttributes<HTMLButtonElement>;

export const buttonClassName =
  'flex h-11 w-full cursor-pointer items-center justify-center gap-[10px] rounded-[12px] bg-[#F74D16] px-4 py-0 text-center text-[15px] leading-[20px] font-semibold text-white hover:bg-[#E64310]';

export function Button({ className, ...buttonProps }: ButtonProps) {
  return <button {...buttonProps} className={`${buttonClassName} ${className ?? ''}`} />;
}
