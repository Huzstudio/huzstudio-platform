import type { ButtonHTMLAttributes } from 'react';
export function Button({
  tone = 'primary',
  className = '',
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & { tone?: 'primary' | 'secondary' | 'danger' }) {
  return (
    <button
      {...props}
      className={`inline-flex min-h-11 items-center justify-center gap-2 rounded-xl px-5 py-2.5 text-sm font-medium transition-colors disabled:cursor-not-allowed disabled:opacity-50 ${tone === 'primary' ? 'bg-[var(--accent)] text-white hover:bg-[var(--accent-hover)]' : tone === 'danger' ? 'bg-red-50 text-red-700 hover:bg-red-100' : 'bg-[var(--surface)] text-[var(--text)] hover:bg-[var(--border)]'} ${className}`}
    />
  );
}
