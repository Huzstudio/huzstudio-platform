import type { InputHTMLAttributes } from 'react';
export function Field({
  label,
  hint,
  id,
  className = '',
  ...props
}: InputHTMLAttributes<HTMLInputElement> & { label: string; hint?: string; id: string }) {
  return (
    <div className={`flex flex-col gap-2.5 ${className}`}>
      <label htmlFor={id} className="text-sm leading-5">
        {label}
      </label>
      <input
        id={id}
        {...props}
        aria-describedby={hint ? id + '-hint' : undefined}
        className="h-11 w-full min-w-0 rounded-xl border border-[var(--border)] bg-white px-3.5 text-[15px] outline-none placeholder:text-[var(--muted)] focus:border-[var(--accent)] disabled:bg-[var(--surface)]"
      />
      {hint && (
        <p id={id + '-hint'} className="text-xs text-[var(--muted)]">
          {hint}
        </p>
      )}
    </div>
  );
}
