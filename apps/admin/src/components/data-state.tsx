'use client';
import Link from 'next/link';
import { Button } from '@cloudflare/kumo/components/button';
export function DataState({
  error,
  retry,
  loading,
}: {
  error?: string;
  retry?: () => void;
  loading?: boolean;
}) {
  return (
    <div
      role={error ? 'alert' : 'status'}
      className="rounded-lg bg-kumo-base px-6 py-12 text-center ring ring-kumo-line"
    >
      <p className="font-medium">{loading ? 'Veriler yükleniyor…' : 'Veriler alınamadı'}</p>
      {error && <p className="mt-2 text-sm text-kumo-subtle">{error}</p>}
      {retry && !loading && (
        <Button className="mt-5" onClick={retry}>
          Yeniden dene
        </Button>
      )}
      {error?.includes('Oturumunuz') && (
        <Link href="/login" className="ml-4 text-kumo-link">
          Giriş yap
        </Link>
      )}
    </div>
  );
}
