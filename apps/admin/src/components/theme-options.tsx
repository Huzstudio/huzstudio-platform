'use client';
import { DropdownMenu } from '@cloudflare/kumo/components/dropdown';
import { SunIcon, MoonIcon, DesktopIcon } from '@phosphor-icons/react';
import { useTheme } from './theme-provider';
export function ThemeOptions() {
  const { preference, selectTheme } = useTheme();
  return (
    <DropdownMenu.RadioGroup
      value={preference}
      onValueChange={selectTheme}
      aria-label="Tema tercihi"
    >
      <DropdownMenu.RadioItem closeOnClick value="light" icon={SunIcon}>
        Açık
        <DropdownMenu.RadioItemIndicator />
      </DropdownMenu.RadioItem>
      <DropdownMenu.RadioItem closeOnClick value="dark" icon={MoonIcon}>
        Koyu
        <DropdownMenu.RadioItemIndicator />
      </DropdownMenu.RadioItem>
      <DropdownMenu.RadioItem closeOnClick value="system" icon={DesktopIcon}>
        Sistem
        <DropdownMenu.RadioItemIndicator />
      </DropdownMenu.RadioItem>
    </DropdownMenu.RadioGroup>
  );
}
