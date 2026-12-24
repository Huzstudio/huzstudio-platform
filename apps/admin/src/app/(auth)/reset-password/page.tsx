import { AuthForm } from '@/features/auth/auth-form';
export default function Page() {
  return (
    <>
      <h1 className="text-2xl font-semibold">Yeni parola belirleyin</h1>
      <p className="mt-2 mb-8 text-sm text-kumo-subtle">
        Kurtarma mesajınızdaki hesap kimliği ve kodu kullanın.
      </p>
      <AuthForm mode="reset" />
    </>
  );
}
