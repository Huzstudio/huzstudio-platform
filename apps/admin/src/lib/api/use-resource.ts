'use client';
import { useCallback, useEffect, useState } from 'react';
import { useRouter } from 'next/navigation';
import type { z } from 'zod';
import { ApiError, message, read } from './client';
export function useResource<T>(
  path: string,
  schema: z.ZodType<T>,
  load: typeof read = read,
  enabled = true,
) {
  const router = useRouter();
  const [state, setState] = useState<{ path: string; data?: T; error?: string; loading: boolean }>({
    path,
    loading: true,
  });
  const [revision, setRevision] = useState(0);
  const reload = useCallback(() => setRevision((value) => value + 1), []);
  useEffect(() => {
    if (!enabled) return;
    let active = true;
    const controller = new AbortController();
    load(path, schema, controller.signal)
      .then((data) => {
        if (active) setState({ path, data, loading: false });
      })
      .catch((error) => {
        if (active) {
          setState({ path, error: message(error), loading: false });
          if (error instanceof ApiError && error.status === 401) router.replace('/login');
        }
      });
    return () => {
      active = false;
      controller.abort();
    };
  }, [path, schema, revision, router, load, enabled]);
  if (!enabled) return { loading: false, data: undefined, error: undefined, reload };
  return state.path === path
    ? { ...state, reload }
    : { loading: true, data: undefined, error: undefined, reload };
}
