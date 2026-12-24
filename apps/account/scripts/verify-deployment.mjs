import { pathToFileURL } from 'node:url';
import { resolveAccountConfiguration } from '../src/lib/auth/policy.ts';

export function verifyDeployment(environment) {
  if (environment.NODE_ENV !== 'production' || environment.ACCOUNT_LOCAL_DEVELOPMENT !== 'false')
    throw new Error('Production mode and explicit local-mode disablement are required.');
  for (const key of [
    'ACCOUNT_APP_ORIGIN',
    'ACCOUNT_AUTH_ORIGIN',
    'ACCOUNT_ISSUER',
    'ACCOUNT_LOCATION_ORIGIN',
  ]) {
    if (!environment[key]) throw new Error('An explicit deployment origin is required.');
  }
  const config = resolveAccountConfiguration(environment);
  const location = new URL(environment.ACCOUNT_LOCATION_ORIGIN);
  if (
    location.protocol !== 'https:' ||
    location.username ||
    location.password ||
    location.pathname !== '/' ||
    location.search ||
    location.hash
  )
    throw new Error('Location service requires an HTTPS origin.');
  if (config.app === config.issuer.slice(0, -1))
    throw new Error('Frontend and issuer must be separate origins.');
  return true;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    verifyDeployment(process.env);
    console.log('Account deployment configuration passed (values withheld).');
  } catch {
    console.error(
      'Account deployment configuration rejected. Check explicit HTTPS origins, local mode and independent cookie secret.',
    );
    process.exitCode = 1;
  }
}
