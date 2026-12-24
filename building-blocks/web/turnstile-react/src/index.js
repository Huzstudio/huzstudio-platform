'use client';
import { createElement, useEffect, useRef } from 'react';
import { loadTurnstile } from './loader.js';
export function TurnstileWidget({
  siteKey,
  action,
  onToken,
  onError,
  theme = 'auto',
  revision = 0,
}) {
  const container = useRef(null);
  useEffect(() => {
    onToken(null);
    let active = true;
    let dispose;
    loadTurnstile()
      .then((api) => {
        if (!active || !container.current) return;
        const fail = () => {
          if (active) {
            onToken(null);
            onError();
          }
        };
        const id = api.render(container.current, {
          sitekey: siteKey,
          action,
          theme,
          language: 'tr',
          size: 'flexible',
          callback: (token) => {
            if (active) onToken(token);
          },
          'expired-callback': fail,
          'error-callback': fail,
          'timeout-callback': fail,
          'response-field': false,
        });
        dispose = () => api.remove(id);
      })
      .catch(() => {
        if (active) {
          onToken(null);
          onError();
        }
      });
    return () => {
      active = false;
      dispose?.();
    };
  }, [siteKey, action, onToken, onError, theme, revision]);
  return createElement('div', { ref: container, style: { width: '100%' } });
}
