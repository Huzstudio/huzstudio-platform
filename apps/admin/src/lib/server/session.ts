import 'server-only';
import { cookies } from 'next/headers';
import { redirect } from 'next/navigation';
import { backendRequest } from './backend';
import { meSchema } from '@/lib/contracts/admin';
export async function requireSession() {
  let response;
  try {
    response = await backendRequest('admin-auth/v1/me', (await cookies()).toString());
  } catch {
    return null;
  }
  if (response.status === 401) redirect('/login');
  if (!response.ok) return null;
  const parsed = meSchema.safeParse(await response.json());
  return parsed.success ? parsed.data : null;
}
