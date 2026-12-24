'use client';
import { DropdownMenu } from '@cloudflare/kumo/components/dropdown';
import { Button } from '@cloudflare/kumo/components/button';
import { PaintBrushIcon } from '@phosphor-icons/react';
import { ThemeOptions } from './theme-options';
export function ThemeMenu() {
  return (
    <DropdownMenu>
      <DropdownMenu.Trigger
        render={<Button variant="ghost" aria-label="Görünüm" icon={PaintBrushIcon} />}
      >
        Görünüm
      </DropdownMenu.Trigger>
      <DropdownMenu.Content align="end">
        <ThemeOptions />
      </DropdownMenu.Content>
    </DropdownMenu>
  );
}
