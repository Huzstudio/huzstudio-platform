'use client';
export function Feedback({
  children,
  success = false,
}: {
  children: React.ReactNode;
  success?: boolean;
}) {
  if (!children) return null;
  return (
    <p
      role={success ? 'status' : 'alert'}
      className={`rounded-lg p-3 text-sm ring ${success ? 'bg-kumo-success-tint text-kumo-success ring-kumo-success/20' : 'bg-kumo-danger-tint text-kumo-danger ring-kumo-danger/20'}`}
    >
      {children}
    </p>
  );
}
