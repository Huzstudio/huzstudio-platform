'use client';
import { useRef, useState } from 'react';
import { useRouter } from 'next/navigation';
import { ApiError, message } from './client';
export function useMutation() {
  const router = useRouter();
  const lock = useRef(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  async function run(action: () => Promise<void>, notice = 'İşlem tamamlandı.') {
    if (lock.current) return false;
    lock.current = true;
    setBusy(true);
    setError('');
    setSuccess('');
    try {
      await action();
      setSuccess(notice);
      return true;
    } catch (error) {
      setError(message(error));
      if (error instanceof ApiError && error.status === 401) router.replace('/login');
      return false;
    } finally {
      lock.current = false;
      setBusy(false);
    }
  }
  return { busy, error, success, run };
}
