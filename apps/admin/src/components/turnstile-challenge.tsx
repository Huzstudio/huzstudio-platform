'use client';
import { useCallback, useEffect, useState } from 'react';
import { z } from 'zod';
import { TurnstileWidget } from '@huzstudio/turnstile-react';
import { Button } from '@cloudflare/kumo/components/button';
import { Feedback } from './feedback';
import { useTheme } from './theme-provider';
import { useResource } from '@/lib/api/use-resource';
const schema = z.object({ enabled: z.boolean(), siteKey: z.string().nullable() });
export function TurnstileChallenge({
  action,
  revision,
  onChange,
}: {
  action: string;
  revision: number;
  onChange: (token: string | null) => void;
}) {
  const config = useResource('admin-auth/v1/challenge', schema);
  const { preference } = useTheme();
  const [error, setError] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const failed = useCallback(() => setError(true), []);
  const changed = useCallback(
    (token: string | null) => {
      if (token) setError(false);
      onChange(token);
    },
    [onChange],
  );
  useEffect(() => {
    if (!config.data || config.error || (config.data.enabled && !config.data.siteKey))
      onChange(null);
    else if (!config.data.enabled) onChange('');
  }, [config.data, config.error, revision, onChange]);
  return (
    <div className="space-y-2">
      {config.data?.enabled && config.data.siteKey && !config.error && (
        <TurnstileWidget
          siteKey={config.data.siteKey}
          action={action}
          onToken={changed}
          onError={failed}
          theme={preference === 'system' ? 'auto' : preference}
          revision={revision + attempt}
        />
      )}
      {config.loading && (
        <p role="status" className="text-sm text-kumo-subtle">
          Güvenlik doğrulaması hazırlanıyor…
        </p>
      )}
      {(config.error || error || (config.data?.enabled && !config.data.siteKey)) && (
        <>
          <Feedback>
            Güvenlik doğrulaması tamamlanamadı. Bağlantınızı kontrol edip tekrar deneyin.
          </Feedback>
          <Button
            type="button"
            onClick={() => {
              setError(false);
              config.reload();
              setAttempt((value) => value + 1);
            }}
          >
            Doğrulamayı yenile
          </Button>
        </>
      )}
    </div>
  );
}
