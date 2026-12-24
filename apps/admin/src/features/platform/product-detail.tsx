'use client';
import { DataState } from '@/components/data-state';
import { useVersionedResource } from '@/lib/api/use-versioned-resource';
import { productSchema } from '@/lib/contracts/platform';
import { ProductEditor } from './product-editor';
export function ProductDetail({ id }: { id: string }) {
  const state = useVersionedResource('admin/v1/products/' + id, productSchema);
  if (!state.data || !state.etag || state.error)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  return (
    <ProductEditor key={state.etag} product={state.data} etag={state.etag} reload={state.reload} />
  );
}
