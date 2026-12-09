# CLAUDE.md

## Agent skills

### Issue tracker

Issues are tracked in GitHub Issues on `cursorcanis/_DOT_NET_apps` via the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

Default canonical vocabulary: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

## Apps in this repo

Each app lives in its own folder with a `README.md` (humans) and a `HANDOFF.md` (agents: architecture, verified versions, gotchas). Read the app's `HANDOFF.md` before changing it, and keep it current when you change architecture, versions or conventions.

- `RecipeBox/`: .NET 11 full-stack showcase. See `RecipeBox/HANDOFF.md`.
