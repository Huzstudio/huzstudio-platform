export type IconName = 'profile' | 'lock' | 'sessions' | 'arrow' | 'back' | 'sign-out' | 'language';
const paths: Record<IconName, React.ReactNode> = {
  language: (
    <>
      <circle cx="12" cy="12" r="10" />
      <path d="M2 12h20M12 2a18 18 0 0 1 0 20 18 18 0 0 1 0-20" />
    </>
  ),
  profile: (
    <>
      <circle cx="12" cy="8" r="4" />
      <path d="M4 22v-3a8 8 0 0 1 16 0v3" />
    </>
  ),
  lock: (
    <>
      <rect x="5" y="10" width="14" height="12" rx="3" />
      <path d="M8 10V7a4 4 0 0 1 8 0v3m-4 5v3" />
    </>
  ),
  sessions: (
    <>
      <rect x="2" y="3" width="16" height="13" rx="2" />
      <path d="M7 21h8m-4-5v5" />
      <rect x="17" y="10" width="6" height="12" rx="1.5" />
    </>
  ),
  'sign-out': <path d="M9 3H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h4m6-14 5 5-5 5M8 12h12" />,
  arrow: <path d="m9 4 8 8-8 8" />,
  back: <path d="m15 4-8 8 8 8" />,
};
export function Icon({ name, className = '' }: { name: IconName; className?: string }) {
  return (
    <svg
      aria-hidden="true"
      width="24"
      height="24"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.6"
      strokeLinecap="round"
      strokeLinejoin="round"
      className={className}
    >
      {paths[name]}
    </svg>
  );
}
