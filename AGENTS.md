# Project instructions

## Changelog

- Update `CHANGELOG.md` in the same change as user-visible features, behavior changes and fixes. Keep pending changes under `[Unreleased]`, grouped using Keep a Changelog categories.
- Describe only differences from the last release, briefly and in plain English. Mark experimental or beta features explicitly. Leave debugging history and implementation details in local notes; do not turn changelog entries into a manual.
- For a release, move the pending entries to the agreed version and date. Do not invent versions or dates, or rewrite published entries without a concrete correction.

## Research boundaries

- Define the required behavior first. Prefer official documentation, licensed community sources, our own code and normal licensed operation/tests.
- Check licenses and provenance before reusing code or assets. Public availability alone does not establish reuse rights.
- Record material interface discoveries briefly in ignored `docs/`: actual source, date/version, finding and license obligations.

Before inspecting proprietary binaries/bytecode, using recovered factory source, extracting vendor resources, accessing private/protected interfaces, or using material with unresolved rights:

1. Pause that research step.
2. Tell the user the exact question, proposed method/scope, alternatives already checked, permission/exception basis and unresolved concerns.
3. Recommend a practical next step. Do not proceed until this review is resolved; user authorization alone does not supply third-party rights.

Continue independent work within established boundaries. Do not repeat hypothetical warnings for routine documented API use.
If a boundary was crossed unexpectedly, stop that part and report the action, concern, affected product code and recommended next step.

## Evidence and distribution

- Distinguish what was requested, inspected, found and actually used. Later sources must not be presented as earlier sources.
- Preserve actual history. Do not claim legal clearance or clean-room development without evidence.
- Keep research and private assessments in ignored local directories; verify they are not tracked. Exclude vendor dumps and unlicensed assets from releases; retain required notices.
- Do not publish audit records, contact rights holders or change repository visibility without explicit instructions.
