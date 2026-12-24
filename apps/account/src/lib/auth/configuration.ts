import 'server-only';
import { resolveAccountConfiguration } from './policy';

export function configuration() {
  return resolveAccountConfiguration(process.env);
}
