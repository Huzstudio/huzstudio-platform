# Shared frontend package

`huzstudio-turnstile-react-0.1.0.tgz` is the versioned package built from
`huzstudio-building-blocks/web/turnstile-react`, also consumed by the admin app.
The widget loader, reset and cleanup are owned by that package; this app owns its
public API configuration and error presentation. No registry publication is assumed.

SHA-256: `63ae13a09ccd98c1690005d6a8abbf78d89ee3f64a77115462ee19be7dae28f3`.
Npm's lock file also verifies the package integrity. Upgrade by consuming a newly
versioned artifact from the source repository, then run the auth integration checks.
