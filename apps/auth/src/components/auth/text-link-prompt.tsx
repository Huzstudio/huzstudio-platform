import { Link } from '@/components/auth/link';
import { Text } from '@/components/auth/text';

export function TextLinkPrompt({
  text,
  linkText,
  href,
  orientation = 'horizontal',
}: {
  text: string;
  linkText: string;
  href: string;
  orientation?: 'horizontal' | 'vertical';
}) {
  return (
    <div
      className={`flex h-fit w-full items-center justify-center gap-[6px] text-center ${orientation === 'vertical' ? 'flex-col' : 'flex-row'}`}
    >
      <Text>{text}</Text>
      <Link href={href}>{linkText}</Link>
    </div>
  );
}
