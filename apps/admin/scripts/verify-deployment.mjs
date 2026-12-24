import { pathToFileURL } from 'node:url';
import { resolveBackendConfiguration } from '../src/lib/server/backend-configuration.ts';

export function verifyDeployment(environment) {
  if (environment.NODE_ENV !== 'production' || environment.ADMIN_LOCAL_BACKEND !== 'false')
    throw new Error('Production mode and explicit local-mode disablement are required.');
  for (const key of ['ADMIN_APP_ORIGIN', 'ADMIN_BACKEND_ORIGIN']) {
    if (!environment[key]) throw new Error('An explicit deployment origin is required.');
  }
  const config = resolveBackendConfiguration(environment);
  if (config.app === config.backend)
    throw new Error('The Admin frontend and its backend require separate origins.');
  return true;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    verifyDeployment(process.env);
    console.log('Admin deployment configuration passed (values withheld).');
  } catch {
    console.error(
      'Admin deployment configuration rejected. Check explicit HTTPS origins and local mode.',
    );
    process.exitCode = 1;
  }
}
