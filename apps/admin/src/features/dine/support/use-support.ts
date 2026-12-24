'use client';
import { useRef, useState } from 'react';
import { useSession } from '@/components/panel-shell';
import { write, message } from '@/lib/api/client';
import type { SupportData } from './support-contracts';
export function useSupport(organizationId: string, reload: () => void) {
  const session = useSession();
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const attempt = useRef<{ fingerprint: string; id: string } | null>(null);
  const lock = useRef(false);
  const path = 'admin/v1/dine/support/' + organizationId;
  const can = (permission: string) => session.permissions.includes('products.dine.' + permission);
  async function save(suffix: string, method: string, data: SupportData): Promise<boolean> {
    if (lock.current) return false;
    if (reason.trim().length < 5) {
      setError('İşlem gerekçesi en az 5 karakter olmalıdır.');
      return false;
    }
    lock.current = true;
    setBusy(true);
    setError('');
    setSuccess('');
    const fingerprint = JSON.stringify({ suffix, method, data, reason });
    if (attempt.current?.fingerprint !== fingerprint)
      attempt.current = { fingerprint, id: crypto.randomUUID() };
    try {
      await write(path + suffix, method, {
        data,
        reason: reason.trim(),
        commandId: attempt.current.id,
      });
      attempt.current = null;
      setSuccess('İşlem tamamlandı.');
      if (suffix === '/workspace') reload();
      return true;
    } catch (e) {
      setError(message(e) + ' Sonucu işlem geçmişinden kontrol edebilirsiniz.');
      return false;
    } finally {
      lock.current = false;
      setBusy(false);
    }
  }
  return { path, can, reason, setReason, busy, error, success, save };
}
export type SupportActions = ReturnType<typeof useSupport>;
