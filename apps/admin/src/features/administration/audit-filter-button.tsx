'use client';
import { Button } from '@cloudflare/kumo/components/button';
import { FunnelSimpleIcon } from '@phosphor-icons/react';
export function AuditFilterButton({ label, onClick }: { label: string; onClick: () => void }) {
  return (
    <Button
      type="button"
      shape="square"
      size="xs"
      variant="ghost"
      icon={FunnelSimpleIcon}
      aria-label={label}
      title={label}
      onClick={onClick}
    />
  );
}
