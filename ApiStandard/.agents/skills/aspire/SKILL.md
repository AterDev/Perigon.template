---
name: aspire
description: >-
  **WORKFLOW SKILL** - Top-level router for this template's Aspire AppHost and CLI. Detects the
  AppHost, enforces safety guardrails, and routes to the right sub-skill.
  USE FOR: Aspire AppHost detected, aspire CLI, distributed app, cloud-native .NET,
  aspire start, aspire stop, aspire resource, aspire deploy, aspire destroy, aspire publish,
  aspire init, aspire new, aspire add, aspire integration list/search, aspire wait,
  aspire describe, aspire ps, aspire dashboard run, aspire doctor, aspire update,
  aspire logs, aspire otel, --include-hidden, aspireify, WithBrowserLogs, custom
  dashboard/resource commands, .aspire/modules recovery, Playwright URL discovery.
  DO NOT USE FOR: non-Aspire .NET projects (use dotnet directly), Azure provisioning
  without Aspire (use azure-prepare), container-only repos with no AppHost, ordinary
  build/test tasks.
  ROUTES TO: the workflow sections below and matching host skills when available. Missing optional skills do not block CLI- or docs-based work.
  FOR SINGLE OPERATIONS: Use the matching workflow below or a host-provided sub-skill when available.
license: MIT
metadata:
  author: Microsoft
  version: "0.0.1"
---

# Aspire

Use this skill when the task involves an Aspire distributed application — operating the
AppHost or its resources through the Aspire CLI rather than falling back to ad-hoc `dotnet`,
`docker`, or shell workflows.

## Detection

Activate when ANY signal is present. Use the **Scope** column to decide whether to route to
the bundled bootstrap workflows (`aspire-init` / `aspireify`) or to a runtime sub-skill:

| Signal | How to Detect | Confidence | Scope |
|--------|---------------|------------|-------|
| C# AppHost | `.csproj` containing `Aspire.AppHost.Sdk` | ✅ Definitive | AppHost present → orchestration / deployment / monitoring |
| File-based C# AppHost | `apphost.cs` with `#:sdk Aspire.AppHost.Sdk` | ✅ Definitive | AppHost present → orchestration / deployment / monitoring |
| TypeScript AppHost | `apphost.ts` file in project | ✅ Definitive | AppHost present → orchestration / deployment / monitoring |
| Aspire config without AppHost | `aspire.config.json` present **and no AppHost** above | High | Bootstrap → `aspireify` (skeleton dropped, needs wiring) |
| Aspire config with AppHost | `aspire.config.json` present **and** AppHost above | High | AppHost present → orchestration / deployment / monitoring |
| Aspire settings | `.aspire/` directory present | High | AppHost present (usually) |
| Generated TS modules | `.aspire/modules/` directory present | High | AppHost present (TS) |
| Service defaults | `Aspire.ServiceDefaults` in project references | Medium | AppHost present |
| **No AppHost, no `aspire.config.json`** | None of the above and user asks to add Aspire | n/a | Bootstrap → `aspire-init` (skeleton drop) |

## Default Workflow

0. **Bootstrap branch** — if **no AppHost exists** in the repo, route to
   [`aspire-init`](#aspire-init) for the skeleton drop. If an AppHost stub exists
   but is **unwired** (no resources declared), route to [`aspireify`](#aspireify).
   Only continue with the steps below once a wired AppHost is present.
1. Confirm workspace is Aspire — identify the AppHost.
2. For runtime tasks, inspect whether the AppHost is already running; start it with `aspire start` only when needed (`aspire start --isolated` in worktrees or whenever shared local state is risky).
3. Before interacting with a resource, use `aspire wait <resource>` or another supported readiness check.
4. Use `aspire describe`, logs, traces, or export when they help answer the task; inspect relevant diagnostics before or after changes as appropriate.
5. Before adding integrations, use `aspire integration search <query>` when the package is unknown, then `aspire add <package>` when ready to mutate the AppHost
6. When code changes, decide whether the AppHost model changed or only one resource changed. Re-run `aspire start` after AppHost changes; otherwise prefer resource commands, runtime watch/HMR, dashboard actions, or IDE-managed debugging as appropriate.

## Key Rules

- When starting an AppHost, use `aspire start` rather than `dotnet run`
- Before interacting with a resource, use `aspire wait <resource>` or another supported readiness check; avoid arbitrary polling when a readiness check is available
- Use `aspire resource <resource-name> <command>` for resource operations such as `stop`, `start`, or `rebuild` when available
- Do not stop or restart the whole AppHost just because one resource changed
- Use `features.defaultWatchEnabled` only for Aspire default watch; do not treat it as per-resource rebuild, restart, or hot reload
- Prefer a resource's own framework/runtime hot reload, HMR, or watch workflow when it already handles the change
- Before editing unfamiliar AppHost APIs, search the Aspire CLI docs when available; if unavailable, use current vendor docs or CLI help and continue independent work
- Use `aspire docs api search <query> --language csharp|typescript` for API reference when the installed CLI supports it
- **Always** `--non-interactive` for agent execution
- Use `aspire integration list --format Json` and `aspire integration search <query> --format Json` for read-only integration discovery
- **Never** install the obsolete Aspire workload
- **Never** edit `.aspire/modules/` directly in TypeScript AppHosts
- Do not deploy, publish, destroy, or apply changes to an external environment unless the task explicitly requests that operation; continue independent local review and preparation when deployment access or approval is missing

## Routing

| Task | Route To |
|------|----------|
| Start, stop, wait, restart, rebuild | → [aspire-orchestration](../aspire-orchestration/SKILL.md) |
| Create a new Aspire project from a template (`aspire new`) | → [aspire-init workflow](#aspire-init) |
| Add Aspire to an existing repo (`aspire init`, drop skeleton) | → [aspire-init workflow](#aspire-init) |
| Wire AppHost / scaffold resource graph / add integrations after `aspire init` | → [aspireify workflow](#aspireify) |
| Deploy, publish, destroy, pipeline steps | → [aspire-deployment workflow](#aspire-deployment) |
| Logs, traces, metrics, dashboard, browser logs | → [aspire-monitoring workflow](#aspire-monitoring) |
| Deployed app monitoring (Azure) | → an Azure diagnostics skill if the host provides one; otherwise use Azure CLI/docs and report access limits. |

## Sub-Skills

### aspire-init
First-run flow only. Owns the skeleton drop for repos that do **not** yet have an AppHost —
picks `aspire new <template>` (greenfield) or `aspire init` (existing repo), runs the CLI,
and hands off to `aspireify` for the actual wiring. Self-deactivates once the skeleton is in
place. Do **not** use it on a repo that already contains an AppHost.

### aspireify
Agentic AppHost wiring after `aspire init` lands the skeleton. Scans the repo, proposes a
resource graph (Postgres / Redis / Rabbit / etc.), edits the AppHost (C#, file-based C#, or
TypeScript), wires `Aspire.ServiceDefaults` + OTel, validates with `aspire start`, then
self-deactivates. Owns current AppHost authoring patterns (`AddNextJsApp`, `AddViteApp`,
`WithBrowserLogs()`, generated `.aspire/modules/`, unified TS `withEnvironment`,
endpoint references, and config/secret migration).

### aspire-orchestration
Lifecycle management: start, stop, wait, resource commands, default watch/HMR guidance, and file-lock recovery.
Safety guardrails that prevent agent self-harm. Owns `aspire ps` / `aspire describe` /
`--include-hidden` inspection and CLI upgrades (`aspire update --self`). Does **not** edit
AppHost code — defers to `aspireify` for wiring.

### aspire-deployment
Multi-target deployment and tear-down: `aspire deploy`, `aspire publish`, `aspire destroy`,
`aspire do <step>`. Targets: Azure Container Apps, App Service, AKS, Kubernetes (Helm),
Docker Compose. Owns current deployment surfaces (Front Door, NSP, AKS hosting, Foundry
`AddPromptAgent`, JS `PublishAs*`, `--pipeline-log-level`) and API names compatible with the target project's package version.

### aspire-monitoring
Observability: `aspire logs`, `aspire otel`, `aspire describe`, `aspire export`,
`aspire dashboard run`. Routes between local Aspire CLI diagnostics, AKS workload tooling,
and deployed-Azure platform tools. Surfaces dashboard features (notification center,
Rebuild command, browser-logs telemetry).

## Project and Host Guidance

This skill ships as project-local template content. Follow the repository instructions,
existing AppHost, and package versions first. Host-provided Aspire skills or additional
project-local bootstrap skills may supplement this guidance when available; their absence
does not block CLI- or docs-based work. Do not assume this bundled copy is running inside an
Aspire plugin.

## Prerequisites

For a task that runs or builds the app, use the SDK and runtime required by that project's
`global.json`, target framework, and package references. Check for an existing Aspire CLI
before CLI operations. Do not install an SDK, CLI, or plugin just to inspect files or perform
work that does not need it; if a required tool is missing, continue with available docs and
static checks, then report what could not be verified.

## References

- [aspire-13-3-breaking-changes.md](references/aspire-13-3-breaking-changes.md) — Every 13.3
  breaking change to scrub from agent-generated code, scripts, and CI snippets (rename of
  `--log-level`, dashboard MCP removal, `NameOutput` → `NameOutputReference`,
  `AddAndPublishPromptAgent` removal, TS `withEnvironment*` deprecation, and the full
  13.2 → 13.3 migration checklist).
- [../aspire-orchestration/references/agent-workflows.md](../aspire-orchestration/references/agent-workflows.md) — Common agent workflows: worktrees, code changes, investigation, integrations, TypeScript generated APIs, secrets, deployment, and Playwright handoff.
- [../aspire-orchestration/references/app-commands.md](../aspire-orchestration/references/app-commands.md) — App lifecycle, bootstrap, update, restore, docs, and integration discovery commands.
- [../aspire-orchestration/references/resource-management.md](../aspire-orchestration/references/resource-management.md) — Resource wait and resource-command guidance.
- [aspire-monitoring workflow](#aspire-monitoring) — App state, logs, traces, search filtering, dashboard links, and export workflows.
- the host-provided Playwright handoff workflow, when available — Playwright handoff after Aspire endpoint discovery.
- [aspire-deployment workflow](#aspire-deployment) — Deployment and pipeline-step workflows.
- current Aspire CLI/docs, plus the [C# AppHost reference](references/csharp-apphosts.md) and [TypeScript AppHost reference](references/typescript-apphosts.md) — API lookup and wiring patterns.
