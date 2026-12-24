import type { ReactElement } from 'react';
export interface TurnstileWidgetProps {
  siteKey: string;
  action: string;
  onToken: (token: string | null) => void;
  onError: () => void;
  theme?: 'auto' | 'light' | 'dark';
  revision?: number;
}
export declare function TurnstileWidget(props: TurnstileWidgetProps): ReactElement;
