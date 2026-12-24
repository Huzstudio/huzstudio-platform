'use client';

import { useEffect } from 'react';

export function AccountSessionMonitor({ signInUrl }: { signInUrl: string }) {
  useEffect(() => {
    let checking = false;
    let expired = false;
    let nextCheckAt = 0;

    async function checkSession() {
      if (checking || expired || document.visibilityState === 'hidden' || Date.now() < nextCheckAt)
        return;
      nextCheckAt = Date.now() + 15000;
      checking = true;
      try {
        const response = await fetch('/api/account/profile', {
          headers: { Accept: 'application/json' },
          cache: 'no-store',
          credentials: 'same-origin',
        });
        if (response.status === 429 || response.status >= 500) {
          nextCheckAt = Date.now() + 60000;
        }
        if (response.status === 401) {
          expired = true;
          window.location.replace(signInUrl);
        }
      } catch {
        // A temporary network failure does not sign the user out.
      } finally {
        checking = false;
      }
    }

    const onVisibilityChange = () => {
      if (document.visibilityState === 'visible') void checkSession();
    };
    const interval = window.setInterval(() => void checkSession(), 15000);
    document.addEventListener('visibilitychange', onVisibilityChange);
    window.addEventListener('focus', checkSession);
    window.addEventListener('pageshow', checkSession);
    void checkSession();

    return () => {
      window.clearInterval(interval);
      document.removeEventListener('visibilitychange', onVisibilityChange);
      window.removeEventListener('focus', checkSession);
      window.removeEventListener('pageshow', checkSession);
    };
  }, [signInUrl]);

  return null;
}
