# Project development contract

## Scope

This independent Next.js application is the frontend for `auth.huzstudio.com`. The separate
`huzstudio-account` application is reserved for `account.huzstudio.com`. This repository uses
Tailwind CSS v4 as its only styling framework. Its auth screens follow the `Design-System` Figma
file. Email/password, registration, verification, reset and MFA forms call the public identity API
through the same-origin BFF. Google/Apple provider buttons remain explicitly disabled until the backend supports them.
The root route redirects to `/signin`.

The `(auth)` route group contains `/signin`, `/register`, `/verify-email`,
`/verification-email-sent`, `/resend-verification-email`, `/verification-link-expired`,
`/forgot-password`, `/check-email`, `/reset-password`, `/password-updated`, `/two-factor`,
`/recovery-code`, `/account-ready`, `/verify-email-change`, and `/signed-in`. The signed-in route is
a server-verified continuation into the separate account application. `/authorize` is a narrow
first-party OIDC bridge for account and an explicitly configured Dine client; see README.md and workspace ADR-0029. It is not an account dashboard.

## Structure and UI

- Use the Next.js App Router and TypeScript.
- Keep application source in `src/` and organize reusable components by responsibility.
- Use Tailwind CSS v4 for styling; do not add component libraries, icon libraries, or design presets
  unless the user requests them. `/signin` uses shared header, form field, button, divider, and social button components.
- Place auth pages in the `(auth)` route group so they share a white layout centered on both axes.
  `AuthScreen` supplies a maximum width of 360px, content-sized height, and 24px vertical gap.
  `HeaderContent` composes
  `Header` and `Description` with an 8px gap; pages supply their own title and description text.
  `FormFields` groups `InputGroup` components vertically with a 16px gap. `Input` is 44px high with a 12px
  radius, 14px horizontal padding, a 1px `#D2D2D7` border, and 15px/20px regular text; placeholder
  text uses `#8E8E93`. Optional leading and trailing content are separated from the input by 8px.
  `Label` uses full width, content height, 13px medium text, 18px line height, and `#000000`; pass
  `htmlFor` to associate it with its form control.
  `InputLink` is a full-width, content-height, right-aligned Next.js link with 13px regular text,
  18px line height, and `#F74D16` text.
  `InputGroup` stacks a `Label` and `Input`, and an optional `InputLink`, from the top left with
  full width, content height, a 6px gap, and no padding. Its label is associated with the input ID.
  `Input` suppresses the browser's focus outline and ring.
  `Button` is full width and 44px high with centered content, a 10px gap, 16px horizontal padding,
  12px radius, `#F74D16` fill, and white 15px/20px semibold text.
  `Divider` uses two flexible 1px `#D2D2D7` bars around 12px regular, 16px-line-height `#86868B`
  text with a 12px gap.
  `SocialButton` matches the base button dimensions and typography. Its Google variant uses a white
  fill, `#D2D2D7` border, `#1F1F1F` Google Sans Flex text, and the 20px Google logo. Its Apple variant
  uses a black fill, white text, and the 20px Apple logo. On `/signin` the variants are stacked with
  a 12px gap.
  `Text` uses regular 14px/20px text in `#6E6E73`. `Link` uses the Next.js link component with medium
  14px/20px text in `#F74D16`. `/signin` places the account creation text and link in a centered row
  with a 6px gap.
  `Header` uses Inter semibold at 34px/40px, -1% letter spacing, centered, with `#1D1D1F` text.
  `Description` uses Inter regular at 15px/20px, centered, with `#6E6E73` text.
- Do not add profile management or active-session management here; those belong to
  `account.huzstudio.com`.
- Keep account management and authentication as separate applications.
- Never commit secrets. Private settings must not be exposed through `NEXT_PUBLIC_*` variables.

## Checks

Run the checks relevant to the change:

```sh
npm ci
npm audit
npm run lint
npm run typecheck
npm run format:check
npm run build
```

Run `npm test` for auth payload/proxy security tests. Browser integration tests use a disposable
Local-delivery backend with `AUTH_TEST_MAILBOX` and `npm run test:e2e`; see README.md. Never send
real emails or expose credentials in test traces. Read README.md before changing the BFF or login flow.
Keep credentials in memory only during MFA and keep email tokens in fragments, not query strings.
Never add arbitrary upstream paths, shared domain cookies or unvalidated return redirects.
