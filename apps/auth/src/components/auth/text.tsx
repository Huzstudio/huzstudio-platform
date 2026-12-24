import type { HTMLAttributes } from 'react';

type TextProps = HTMLAttributes<HTMLSpanElement>;

export function Text({ className, ...textProps }: TextProps) {
  return (
    <span
      {...textProps}
      className={`text-[14px] leading-[20px] font-normal text-[#6E6E73] ${className ?? ''}`}
    />
  );
}
