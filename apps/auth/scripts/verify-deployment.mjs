import { pathToFileURL } from 'node:url';
import { ssoConfiguration } from '../src/lib/server/authorization-policy.ts';

export function verifyDeployment(environment) {
  if (environment.NODE_ENV !== 'production' || environment.AUTH_LOCAL_BACKEND !== 'false')
    throw new Error('Production mode and explicit local-mode disablement are required.');
  for (const key of ['AUTH_APP_ORIGIN', 'AUTH_BACKEND_ORIGIN', 'AUTH_ACCOUNT_ORIGIN']) {
    if (!environment[key]) throw new Error('An explicit deployment origin is required.');
  }
  const config = ssoConfiguration(environment);
  if (new Set([config.app, config.backend, config.account]).size !== 3)
    throw new Error('Auth, Account and backend require separate origins.');
  return true;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    verifyDeployment(process.env);
    console.log('Auth deployment configuration passed (values withheld).');
  } catch {
    console.error(
      'Auth deployment configuration rejected. Check explicit HTTPS origins, local mode and independent cookie secret.',
    );
    process.exitCode = 1;
  }
}
