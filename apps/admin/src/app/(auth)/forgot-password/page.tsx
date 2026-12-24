import { AuthForm } from '@/features/auth/auth-form';
export default function Page() {
  return (
    <>
      <h1 className="text-2xl font-semibold">Parolanızı mı unuttunuz?</h1>
      <p className="mt-2 mb-8 text-sm text-kumo-subtle">Hesabınıza ait e-posta adresini girin.</p>
      <AuthForm mode="forgot" />
    </>
  );
}
