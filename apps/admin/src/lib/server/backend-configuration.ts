export function resolveBackendConfiguration(environment: Record<string, string | undefined>) {
  const app = new URL(environment.ADMIN_APP_ORIGIN ?? 'http://localhost:3000');
  const backend = new URL(environment.ADMIN_BACKEND_ORIGIN ?? 'http://127.0.0.1:5082');
  const local = environment.ADMIN_LOCAL_BACKEND === 'true';
  const loopback = (url: URL) => ['localhost', '127.0.0.1', '[::1]'].includes(url.hostname);
  for (const url of [app, backend]) {
    if (
      url.username ||
      url.password ||
      url.pathname !== '/' ||
      url.search ||
      url.hash ||
      (url.protocol !== 'https:' && !(url.protocol === 'http:' && loopback(url)))
    )
      throw new Error('Invalid server origin configuration');
  }
  if (local && !(loopback(app) && loopback(backend)))
    throw new Error('Local cookies require loopback origins');
  if (!local && (app.protocol !== 'https:' || backend.protocol !== 'https:'))
    throw new Error('Secure backend and frontend origins are required');
  return { app: app.origin, backend: backend.origin, local };
}
