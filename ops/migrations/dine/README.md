# Scoped legacy Dine account import

See [ADR-0038](../../../docs/architecture/decisions/0038-scoped-legacy-dine-import.md).
This is an explicitly authorized operator procedure, not an application endpoint.
No source writes, DNS changes, legacy deployments, session imports or password resets.

1. Read one owner's identity, restaurants, domains, MFA inventory and all restaurant-scoped
   menu/category/product/group/option/version/publication/backup/event rows in **one read-only
   SQL statement**. Save `source-snapshot.json` outside Git, directory 0700/files 0600.
   Exclude auth reset/confirmation/session secrets; retain only the password hash needed for
   credential compatibility. Separately read lifecycle status and financial-operation references
   into `source-auxiliary.json`; active accounts only, no pending MFA/lifecycle migration.
2. Review every source table and metadata/asset reference. The scripts support one restaurant,
   no source MFA, one SVG logo and no product images. Additional assets, identity providers,
   paid subscriptions or pending transactions require extending/reviewing this mapping first.
   A historical checkout reference is provenance, never proof of a paid entitlement.
3. Run `prepare-snapshot.py DIRECTORY --source-project PROJECT_REF`. It preserves IDs and
   integer prices, makes a deterministic organization ID and rewrites the logo reference.
   Validate draft/publication/backup trees with the current Dine domain model. Normalize the
   source SVG through current `SvgRasterizer.Rasterize` into `logo.webp` in the private directory.
4. Run `build-payload.py DIRECTORY` once. It generates fresh identity/security/concurrency
   stamps. Freeze this payload before applying; do not regenerate it for a retry.
5. Require successful Platform CI, including real PostgreSQL imported-password login/rehash
   tests, and verify that the deployed Public API image contains that commit. Auth sign-in must
   allow existing short passwords; registration/reset retain their normal password policy.
6. Copy the three private files (`payload.json`, `source-snapshot.json`, `logo.webp`) and
   `import-account.py` to a root-owned 0700 directory on the backend. Run the importer without
   flags first. Every DB insert is validated in a transaction ending in ROLLBACK. Existing
   scoped records/email/QR conflicts fail closed. Never print SQL errors containing private rows.
7. Run `python3 import-account.py DIRECTORY --apply --password-compatibility-verified` only
   after the deployed compatibility check. The helper locks the deployment lock, copies the
   logo only into `huzstudio-dine-next-assets`, reads it back and compares SHA-256, then commits
   Dine, Platform and Public identity in that order. Identity is last so login cannot expose an
   incomplete tenant. No application gains cross-database privileges.
8. The root-private `receipt.json` binds the payload SHA-256 and each committed phase. Each
   table is verified by an exact JSON-record set comparison, including timestamps, snapshots,
   IDs and prices. An unchanged completed import can be verified again without duplicate writes.
   A failed/ambiguous phase stops for operator review; do not regenerate the payload or blindly
   rerun around a differing phase. Never overwrite existing unrelated data. If removal is needed,
   first disable only the imported account/access and remove only the receipt's owned records in
   reverse dependency order under a separately reviewed transaction. The legacy remains intact.

Domain records deliberately remain pending/inactive until real ingress/TLS checks pass.
Preserved legacy domain exceptions and over-quota data do not create a paid subscription.
Actual customer-password login cannot be claimed without the customer's password; matching
source/target hash plus synthetic PostgreSQL login/rehash tests establish migration compatibility.
Source snapshots and receipts contain personal data: keep their access restricted and apply the
operator retention policy after cutover/rollback acceptance.
