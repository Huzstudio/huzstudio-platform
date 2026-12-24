# Account UI

The supplied account/settings screenshots define this application's visual direction: white
background, generous spacing, dark headings, quiet gray descriptions, rounded fields and blue
actions. Account uses Inter and responsive layouts; there is no dependency on another checkout's
source files or a UI component package. The workspace's listed design checkout is not present on
this machine, so this application owns its small semantic token set in `src/app/globals.css`.

Shared presentation components live under `src/components/ui`; settings rows, page headings and
feature editors live under `src/components/account`. Pages compose them and perform server-side
access checks. Use semantic CSS variables for text, border, surface and accent colors. Error text
and keyboard focus remain visible. Labels, status announcements, loading and disabled states are
part of the shared form patterns. No pretend success, sample user data or unsupported action appears.

Profile location selectors use the same country/ADM1/ADM2 catalog as registration, with automatically loaded, alphabetically sorted
country and parent-bound administrative options. All catalog pages load automatically;
changing a parent clears its descendants and cancels stale requests. Backend validation remains authoritative.

Routes: `/` settings index; `/profile` profile/photo; `/security` email and password change;
`/language` shared application language preference; `/sessions` active session management and sign-out across all devices. No product/subscription or
restaurant functionality is included. Account lifecycle supports freezing (successful login
reactivates) and 14-day delayed deletion (successful login before the deadline cancels). Both show
explicit consequences and require password/MFA proof, confirmation and sign-out. MFA setup,
activation, removal and recovery-code renewal use the scoped backend contract, without shared
cookies. Sensitive setup keys/codes live in component memory only.
