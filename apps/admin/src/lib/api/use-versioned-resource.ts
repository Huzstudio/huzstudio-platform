'use client';
import { useCallback, useEffect, useState } from 'react';
import { useRouter } from 'next/navigation';
import type { z } from 'zod';
import { ApiError, message, readVersioned } from './client';
export function useVersionedResource<T>(path: string, schema: z.ZodType<T>) {
  const router = useRouter();
  const [revision, setRevision] = useState(0);
  const [state, setState] = useState<{
    path: string;
    data?: T;
    etag?: string;
    error?: string;
    loading: boolean;
  }>({ path, loading: true });
  const reload = useCallback(() => setRevision((v) => v + 1), []);
  useEffect(() => {
    let active = true;
    const controller = new AbortController();
    readVersioned(path, schema, controller.signal)
      .then((result) => {
        if (active) setState({ path, ...result, loading: false });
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
  }, [path, schema, revision, router]);
  return state.path === path
    ? { ...state, reload }
    : { loading: true, data: undefined, etag: undefined, error: undefined, reload };
}
