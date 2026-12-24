import type { InputHTMLAttributes, ReactNode } from 'react';

type InputProps = InputHTMLAttributes<HTMLInputElement> & {
  leading?: ReactNode;
  trailing?: ReactNode;
};

export function Input({ leading, trailing, className, ...inputProps }: InputProps) {
  return (
    <div className="flex h-11 w-full items-center gap-2 rounded-[12px] border border-[#D2D2D7] bg-white px-[14px]">
      {leading}
      <input
        {...inputProps}
        className={`min-w-0 flex-1 text-[15px] leading-[20px] font-normal tracking-normal placeholder:text-[#8E8E93] focus:outline-none focus:ring-0 ${className ?? ''}`}
      />
      {trailing}
    </div>
  );
}
