'use client';
import { useRef, useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { Feedback } from './feedback';
import { Dialog } from '@cloudflare/kumo/components/dialog';
export function ConfirmAction({
  label,
  title,
  description,
  onConfirm,
  disabled = false,
  destructive = false,
}: {
  label: string;
  title: string;
  description: string;
  onConfirm: () => Promise<void | boolean>;
  disabled?: boolean;
  destructive?: boolean;
}) {
  const lock = useRef(false);
  const [error, setError] = useState('');
  const [open, setOpen] = useState(false);
  const [pending, setPending] = useState(false);
  async function confirm() {
    if (lock.current) return;
    lock.current = true;
    setError('');
    setPending(true);
    try {
      const succeeded = await onConfirm();
      if (succeeded !== false) setOpen(false);
      else setError('İşlem tamamlanamadı. Sayfadaki hata mesajını kontrol edin.');
    } catch {
      setError('İşlem tamamlanamadı. Lütfen tekrar deneyin.');
    } finally {
      lock.current = false;
      setPending(false);
    }
  }
  return (
    <Dialog.Root
      open={open}
      onOpenChange={(value) => {
        if (!pending) setOpen(value);
      }}
    >
      <Dialog.Trigger
        render={
          <Button
            variant={destructive ? 'secondary-destructive' : 'secondary'}
            disabled={disabled}
          />
        }
      >
        {label}
      </Dialog.Trigger>
      <Dialog size="sm" className="p-6">
        <Dialog.Title>{title}</Dialog.Title>
        <Dialog.Description className="mt-2 text-sm">{description}</Dialog.Description>
        <Feedback>{error}</Feedback>
        <div className="mt-6 flex justify-end gap-3">
          <Dialog.Close render={<Button disabled={pending} />}>Vazgeç</Dialog.Close>
          <Button
            variant={destructive ? 'destructive' : 'primary'}
            disabled={pending}
            onClick={confirm}
          >
            {pending ? 'İşleniyor…' : label}
          </Button>
        </div>
      </Dialog>
    </Dialog.Root>
  );
}
