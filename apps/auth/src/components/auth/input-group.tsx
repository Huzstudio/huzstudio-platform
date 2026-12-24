import type { ComponentProps, ReactNode } from 'react';
import { Input } from '@/components/auth/input';
import { InputLink } from '@/components/auth/input-link';
import { Label } from '@/components/auth/label';

type InputGroupProps = {
  label: ReactNode;
  inputProps: ComponentProps<typeof Input> & { id: string };
  inputLinkProps?: ComponentProps<typeof InputLink> & { children: ReactNode };
  className?: string;
};

export function InputGroup({ label, inputProps, inputLinkProps, className }: InputGroupProps) {
  return (
    <div
      className={`flex h-fit w-full flex-col items-start justify-start gap-[6px] p-0 ${className ?? ''}`}
    >
      <Label htmlFor={inputProps.id}>{label}</Label>
      <Input {...inputProps} />
      {inputLinkProps && <InputLink {...inputLinkProps} />}
    </div>
  );
}
