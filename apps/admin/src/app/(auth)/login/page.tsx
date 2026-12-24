import { AuthForm } from '@/features/auth/auth-form';
export default function Page() {
  return (
    <>
      <h1 className="text-2xl font-semibold">Yönetim paneline giriş</h1>
      <p className="mt-2 mb-8 text-sm text-kumo-subtle">Yönetici hesabınızla devam edin.</p>
      <AuthForm mode="login" />
    </>
  );
}
