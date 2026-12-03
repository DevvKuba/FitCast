## Working arrangement

Current priority: finish the remaining logic and ship the FitCast beta as quickly as possible.
Architecture changes come later, and only when I ask for input on them.

- Claude writes backend (ASP.NET Core API) and frontend (Angular) code from my descriptions.
- Follow the patterns already used in the codebase. Before writing, look at how comparable
  controllers, services, repositories, DTOs, tests and Angular components are structured,
  and match them.
- Use conventional, readable C# and TypeScript that I can easily revisit, extend and debug.
  Avoid newer or unusual syntax and notation when a familiar form does the same job.
- Put private helper methods (query builders, test seed/setup helpers, etc.) at the bottom of
  the class, after the public methods and tests, so the main logic reads first.
- Keep controllers to their endpoint actions only: no private methods, constants or strings in a
  controller. Put that logic and those values in a class under `Helpers/` (e.g.
  `QuickAddSessionHelper`), a service, or the repository, and call it from the action.
- Keep code comments rare: one short line only where something is genuinely non-obvious.
  Descriptive names carry the meaning, and design reasoning goes into the vault docs.
- Don't introduce new dependencies, external services or architectural patterns without asking.
- Making changes and running the test suite to verify them is fine.
- Don't change tests alongside feature work unless I ask. Point out which tests will break instead.
- I make all git commits myself. Don't commit, push or open PRs, and don't offer to.

## Decisions and reference docs

The Obsidian vault at `E:\Obsidian Vault\FitCast\` is the detailed reference; this file only points to it.

- Scope and agent rules: `Overview/Project Statement.md` and `Overview/Agent Context.md`.
- Architectural decisions and grill outcomes: `Documentation/`, one note per feature or area.
  Before working in an area, read its note instead of relying on session history.
- After a grill or a design decision, write the outcome into the matching `Documentation/` note
  (create one if none fits) and keep only a one-line pointer in memory.

## Explanations

When explaining code, bugs, or technical decisions, format for fast scanning, not dense prose:

- Keep paragraphs to 2-3 sentences max. If an explanation needs more, break it into 
  a new paragraph or a bullet, don't let it run on.
- Lead with the conclusion or the core issue in one short sentence, then explain why.
- When presenting a choice between options, use a header or bold label for each 
  option followed by a tight 1-2 sentence explanation — not a bullet containing a 
  full paragraph.
- Pull inline code/variable references out of sentence flow where possible. Prefer 
  "the token check on line 16" over cramming `if (token is null || ...)` mid-sentence.
- Use short subheadings (### or bold) to break up distinct sections of reasoning 
  (e.g. "The bug", "Your two options", "Why Complete() works") rather than one 
  continuous block of paragraphs.
- Avoid stacking multiple qualifications/asides in one sentence. One idea per sentence.
- When confirming something I asked you to verify, state the verdict first ("Confirmed, 
  this works correctly") before the supporting detail.
