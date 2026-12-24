'use client';
import { useTranslations } from '@huzstudio/i18n/react';

import { useCallback, useEffect, useState } from 'react';
import { TurnstileWidget } from '@huzstudio/turnstile-react';
import { authRead } from '@/lib/auth/client';

type Config = { enabled: boolean; siteKey: string | null };
export function TurnstileChallenge({
  action,
  revision,
  onChange,
}: {
  action: string;
  revision: number;
  onChange: (token: string | null) => void;
}) {
  const t = useTranslations();
  const [config, setConfig] = useState<Config | null>(null);
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const onError = useCallback(() => {
    setFailed(true);
    onChange(null);
  }, [onChange]);
  useEffect(() => {
    const controller = new AbortController();
    authRead('challenge', controller.signal)
      .then((data: unknown) => {
        if (
          !data ||
          typeof data !== 'object' ||
          !('enabled' in data) ||
          typeof data.enabled !== 'boolean' ||
          !('siteKey' in data) ||
          !(typeof data.siteKey === 'string' || data.siteKey === null) ||
          (data.enabled && !data.siteKey)
        )
          throw new Error('Invalid challenge configuration');
        setConfig(data as Config);
      })
      .catch(() => {
        if (!controller.signal.aborted) onError();
      });
    return () => controller.abort();
  }, [attempt, onError]);
  useEffect(() => {
    if (config && !config.enabled) onChange('');
  }, [config, revision, onChange]);
  if (failed)
    return (
      <div className="flex w-full flex-col gap-2 text-center text-[13px] leading-[18px] text-[#6E6E73]">
        <p role="alert">{t('Security verification is unavailable.')}</p>
        <button
          className="cursor-pointer text-[#F74D16]"
          type="button"
          onClick={() => {
            setFailed(false);
            setConfig(null);
            onChange(null);
            setAttempt((value) => value + 1);
          }}
        >
          {t('Try again')}
        </button>
      </div>
    );
  if (!config)
    return (
      <p role="status" className="text-center text-[13px] text-[#6E6E73]">
        {t('Preparing security verification…')}
      </p>
    );
  return config.enabled && config.siteKey ? (
    <TurnstileWidget
      siteKey={config.siteKey}
      action={action}
      revision={revision + attempt}
      theme="light"
      onToken={onChange}
      onError={onError}
    />
  ) : null;
}
