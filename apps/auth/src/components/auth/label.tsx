import type { LabelHTMLAttributes } from 'react';

type LabelProps = LabelHTMLAttributes<HTMLLabelElement>;

export function Label({ className, ...labelProps }: LabelProps) {
  return (
    <label
      {...labelProps}
      className={`block h-fit w-full text-[13px] leading-[18px] font-medium text-[#000000] ${className ?? ''}`}
    />
  );
}
