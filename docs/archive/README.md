# Previous workspace

The architecture decisions, operating notes and Hetzner references were imported from
workspace commit `8cd82759120dae0829352a793b21909eff05c5c8`. They preserve historical topology
and migration decisions. Use the current application runbooks for production changes.

[Old workspace PR 1](./old-workspace-pr-1.patch) preserves the unmerged operator-workspace
proposal. Its ADR number was reused on main. The patch is reference material.

The old workspace bootstrap, formatter configuration and split-repository staging scripts
were retired. Current backend operations are under [backend/ops](../../backend/ops).
The current Dine deployment is documented in the [Dine runbook](https://github.com/Huzstudio/dine/blob/main/docs/cutover.md).
