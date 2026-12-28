# Subagent Delegation Rules (Gemini Helium)

To keep the primary conversation focused on planning, coordination, and verification, agents working in **AydoganERP** MUST follow this delegation workflow:

- **Core rule:** Unless the user explicitly requests direct execution or specifies a different model for a task, the primary/coordinator agent MUST delegate implementation, multi-file edits, migrations, and test-writing work to a `self` subagent (or `research` for read-only exploration) via `invoke_subagent` using a **Gemini Helium** model:
  - Default: `Model: "Gemini Helium (High)"` for implementation, refactoring, migrations, complex debugging, and test writing.
  - Lightweight: `Model: "Gemini Helium (Medium)"` for routine or narrowly scoped tasks (e.g., documentation updates, small repetitive edits, targeted checks).
- **Coordinator responsibilities:**
  - Analyze requirements, clarify ambiguities with the user, and prepare a concrete, self-contained task brief referencing relevant `AGENTS.md` and `docs/rules/*.md` constraints.
  - Launch independent workstreams in parallel subagents when files/modules do not overlap, or sequentially per phase when migrations or shared contracts depend on prior steps.
  - Do not poll in a loop after `invoke_subagent`; wait for the subagent's completion message, verify the result (diffs, builds, tests, or line counts as applicable), and report concisely to the user with clickable `file://` links.
- **Exceptions:** Single-command checks, 1–2 line trivial edits, or pure Q&A where spawning a subagent would only add latency without saving context.
