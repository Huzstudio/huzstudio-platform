'use client';
import { useTranslations } from '@huzstudio/i18n/react';
export function Divider({ children = 'or continue with' }: { children?: string }) {
  const t = useTranslations();
  return (
    <div aria-label={t(children)} className="flex h-fit w-full items-center gap-3" role="separator">
      <span aria-hidden="true" className="h-px flex-1 bg-[#D2D2D7]" />
      <span className="shrink-0 text-[12px] leading-[16px] font-normal text-[#86868B]">
        {t(children)}
      </span>
      <span aria-hidden="true" className="h-px flex-1 bg-[#D2D2D7]" />
    </div>
  );
}
