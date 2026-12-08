# House rules for reviewers

A brief to paste into the prompt of any generic reviewer you run over a published skill in this repo:
`skill-tighten`'s rounds, `skill-creator`'s validator, a review subagent. Generic advice says "state
each fact once" and "cut what isn't load-bearing", which, unqualified, removes structures this repo
requires (see Step 8 of [authoring-steps.md](authoring-steps.md#step-8--audit-and-hand-off)). Replace
`<skill-dir>` with the skill's path, and add any section the skill keeps on purpose.

```text
House rules of this repository override generic advice; do not report findings that would break
them (AGENTS.md has the full rules):
- Required in SKILL.md: frontmatter with name + description, and no keys beyond license,
  allowed-tools and metadata (description at most 1024 characters, with "Use this whenever" trigger phrases and SKIP lines); a routing table to
  references/assets; the bold line telling the agent to open the reference and start from its asset,
  which names traps on purpose; "## Version compatibility"; a best-practices section; "## Validation"
  stating the coverage tier.
- Required in each reference: when to read it; Building blocks with Umbraco docs as `.md` URLs; a
  Docs corrections table for disproved doc snippets; a Done section naming the rules the user must
  hear; "## Contents" when over 100 lines.
- Other sections are optional. Never ask for a section to be added: this pass trims, it doesn't grow
  the skill.
- assets/ are verbatim templates with <Placeholder> tokens, compiled and tested by
  <skill-dir>/examples/. examples/ and evals/ are repo validation material, never loaded by an agent
  using the skill: review them only for contradiction of the skill, and never suggest deleting them.
- A fact is stated once, with these exceptions: the bold trap line may name a trap a Docs corrections
  row also records; best-practice bullets may summarise what a reference gives the procedure for; a
  Docs corrections row is required even where prose says the same; comments in assets may repeat a
  reference, because assets are copied into user projects and must stand alone; docs links may repeat
  across references.
```
