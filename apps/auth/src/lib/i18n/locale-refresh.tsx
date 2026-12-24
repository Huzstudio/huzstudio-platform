'use client';
import { useEffect } from 'react';
import { useRouter } from 'next/navigation';
export function LocaleRefresh() {
  const router = useRouter();
  useEffect(() => {
    let refreshedAt = 0;
    const refresh = () => {
      if (document.visibilityState !== 'visible' || Date.now() - refreshedAt < 5000) return;
      refreshedAt = Date.now();
      router.refresh();
    };
    window.addEventListener('focus', refresh);
    document.addEventListener('visibilitychange', refresh);
    return () => {
      window.removeEventListener('focus', refresh);
      document.removeEventListener('visibilitychange', refresh);
    };
  }, [router]);
  return null;
}
