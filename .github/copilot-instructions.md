## pilotfish / Agent Orchestration

Repository-local brake over the global pilotfish policy (`~/.claude/CLAUDE.md`, v1.3.10).
For this repository, do not delegate by default.

Discretionary delegation requires at least one of these conditions:
- repository-wide exploration is required;
- stable same-shape mechanical repetition over more than five files, fully
  specifiable in one brief (the count is a repo-local floor; pilotfish itself
  qualifies on shape and brief stability, not on a number);
- the task can be specified without architectural ambiguity;
- fresh-context independence is worth more than the cost of reconstructing context.

Keep architecture decisions, reverse-engineering conclusions, rendering decisions,
engine/editor architecture, coupled single-bug investigation, and small localized
changes in the main session.

This brake governs discretionary delegation only; it does not waive the
risk-triggered review gates. Security or trust boundaries, destructive /
irreversible / external mutation, data / schema / serialization / migration work,
releases, and material cross-component acceptance make `plan-verifier` (before
approval) and `verifier` (after implementation) mandatory. Reverse-engineering
conclusions and PSX-to-C# port fidelity calls are not by themselves risk triggers.

Role usage:
- `scout` / `Explore` — broad code discovery only; their findings are inputs, not verified outputs;
- `plan-verifier` — read-only readiness review of one Plan envelope or slice before approval; returns READY or REVISE;
- `security-reviewer` — read-only pre-approval security analysis; security work never goes to the general executors;
- `mech-executor` — fully specified mechanical edits, as one collected worker rather than a fan-out of writers;
- `executor` — implementation tasks with clear scope and done criteria;
- `security-executor` — approved security work only, after `security-reviewer`;
- `verifier` — non-trivial completed changes before reporting them done; returns CONFIRMED, REFUTED, or INCONCLUSIVE.

Invoke named roles without a `model` argument: their routing lives in the agent
definitions. Only a truly ad-hoc agent sets `model` explicitly — never let a
fan-out inherit the main-session model.

## OpenSpec

Depuis le 2026-12-22, un nouveau chantier de ce dépôt (convertisseur vers un projet
CasaEngine, menus de DBZ Legends refaits dans CasaEngine.Editor) se planifie en
changement OpenSpec, dans `openspec/changes/<id>/` :
- créer le changement avec le skill `openspec-propose`, l'exécuter avec `openspec-apply-change` ;
- tous les artefacts OpenSpec sont en français ; les titres de structure et les mots-clés
  SHALL/MUST restent en anglais, parce que la validation d'OpenSpec en dépend ;
- le contexte, les règles par artefact et les actions de cycle de vie sont dans
  `openspec/config.yaml` ; contrôle : `openspec validate --all` ;
- le moteur et l'éditeur vivent dans CasaEngineMonogame, qui a son propre `openspec/`.
  Un changement d'ici cite par identifiant le changement CasaEngine dont il dépend, et la
  tâche concernée reste ⚠️ tant que ce changement n'est pas archivé ;
- les plans déjà ouverts dans `docs/tasks/` y restent jusqu'à leur fin ;
- les skills `.claude/skills/openspec*` sont des copies de `.agents/skills/` régénérées par
  `openspec update` : ne pas les modifier à la main.

The pilotfish delegation brake above still applies to OpenSpec work.

# Shell tools available

The repository is developed on Windows.

Available tools:
- `rg` / ripgrep is installed and should be preferred for fast code search.
- `fd` is installed and must be preferred for file discovery.
- `jq` is installed and must be used for JSON inspection.
- `yq` is installed and must be used for YAML/XML/INI/CSV inspection.
- `ast-grep` is installed and should be used for structural code search when plain text search would be too noisy.

Usage rules:
- Prefer `rg "pattern" .` for precise code search.
- If `rg` fails or is unavailable, fall back to VS Code search or PowerShell search.
- Never run broad recursive listing commands like `dir /s`, `tree /f`, or unfiltered `Get-ChildItem -Recurse`.
- Prefer `fd` with extension and depth filters.
- Prefer `rg` with path, glob, context, and file-type filters.
- Prefer `jq`/`yq` to extract only relevant fields from structured files.

At the start of a task, the agent may verify tools with:
- `rg --version`
- `fd --version`
- `jq --version`
- `yq --version`
- `ast-grep --version`
