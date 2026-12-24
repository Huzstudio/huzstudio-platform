import { defineConfig, globalIgnores } from 'eslint/config';
import nextVitals from 'eslint-config-next/core-web-vitals';
import nextTs from 'eslint-config-next/typescript';

const eslintConfig = defineConfig([
  ...nextVitals,
  ...nextTs,
  // Override default ignores of eslint-config-next.
  globalIgnores([
    // Default ignores of eslint-config-next:
    '.next/**',
    '.next-dev/**',
    'out/**',
    'build/**',
    'next-env.d.ts',
    'src/app/(auth)/forgot-password/page 2.tsx',
    'src/app/(auth)/layout 2.tsx',
    'src/app/(auth)/register/page 2.tsx',
    'src/app/(auth)/reset-password/page 2.tsx',
    'src/app/(auth)/verify-email/page 2.tsx',
  ]),
]);

export default eslintConfig;
