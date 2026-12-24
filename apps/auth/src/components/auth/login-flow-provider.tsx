'use client';
import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import type { Credentials } from '@/lib/auth/submission';

const LoginFlow = createContext<{
  credentials: Credentials | null;
  remember: (value: Credentials | null) => void;
} | null>(null);
export function LoginFlowProvider({ children }: { children: ReactNode }) {
  const [credentials, setCredentials] = useState<Credentials | null>(null);
  const remember = useCallback((value: Credentials | null) => setCredentials(value), []);
  useEffect(() => {
    if (!credentials) return;
    const timer = setTimeout(() => setCredentials(null), 5 * 60 * 1000);
    return () => clearTimeout(timer);
  }, [credentials]);
  return <LoginFlow.Provider value={{ credentials, remember }}>{children}</LoginFlow.Provider>;
}
export function useLoginFlow() {
  const flow = useContext(LoginFlow);
  if (!flow) throw new Error('LoginFlowProvider is required');
  return flow;
}
