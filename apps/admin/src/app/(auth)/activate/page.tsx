import { AuthForm } from '@/features/auth/auth-form';
export default function Page() {
  return (
    <>
      <h1 className="text-2xl font-semibold">Huzstudio’ya davetlisiniz</h1>
      <p className="mt-2 mb-8 text-sm text-kumo-subtle">
        Yönetici davetinizi kabul edip parolanızı belirleyin.
      </p>
      <AuthForm mode="activate" />
    </>
  );
}
