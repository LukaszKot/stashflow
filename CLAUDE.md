# CLAUDE.md — stashflow

This repo follows the portfolio cooperation rules in [`../platform/CLAUDE.md`](../platform/CLAUDE.md) (a private sibling repo): the PA ticket flow, red then green, ADRs in `docs/adr/`, Terraform via CI only, and the autonomy tiers. Read them before starting any ticket. The rules below only add to them.

## Jira

- Project **PA** (`Portfolio Apps`, https://lukaszkot03.atlassian.net), label **`stashflow`**.
- Epics start at PA-395. Ticket summaries carry no code prefix; dependencies are "Blocks" links.

## Repo-specific rules

- **This repo is public.** Never commit secrets, personal data, tenant, subscription or other cloud identifiers, or real financial data. Cloud identifiers belong in Key Vault or GitHub Actions variables and secrets. Examples and golden tests use made-up figures; the owner's real rule set lives only in the database.
- **Requirements:** `docs/design-spec.md` is the source of truth. Change it in the same PR as the work that depends on the change.
- **Design:** `docs/design/solution/solution-plan.md` (layout, endpoints, data model, infrastructure), `docs/design/solution/test-scenarios.md` and `docs/design/contexts/context-map.md`.
- `main` is protected: every change goes through a PR.
