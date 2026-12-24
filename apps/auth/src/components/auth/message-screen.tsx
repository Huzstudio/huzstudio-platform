import Image from 'next/image';
import type { ReactNode } from 'react';
import { AuthScreen } from '@/components/auth/auth-screen';
import { ButtonLink } from '@/components/auth/button-link';
import { HeaderContent } from '@/components/auth/header-content';
import { TextLinkPrompt } from '@/components/auth/text-link-prompt';

type MessageScreenProps = {
  icon: string;
  title: ReactNode;
  description: ReactNode;
  action: string;
  href: string;
  footer?: {
    text: string;
    linkText: string;
    href: string;
  };
};

export function MessageScreen({
  icon,
  title,
  description,
  action,
  href,
  footer,
}: MessageScreenProps) {
  return (
    <AuthScreen>
      <Image alt="" aria-hidden="true" height={64} src={icon} unoptimized width={64} />
      <HeaderContent
        className="p-[10px]"
        description={description}
        descriptionClassName="leading-[22px]"
        title={title}
      />
      <ButtonLink href={href}>{action}</ButtonLink>
      {footer && (
        <TextLinkPrompt href={footer.href} linkText={footer.linkText} text={footer.text} />
      )}
    </AuthScreen>
  );
}
