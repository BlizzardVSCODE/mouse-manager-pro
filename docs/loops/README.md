# Loops: Ralph + Gauntlet

Two loops ran together while Mouse Manager Pro was built. Each round is logged in its own file, appended as the work continues.

| Loop | Skill used | Log | What it does |
| --- | --- | --- | --- |
| **Ralph** | `ralph-loop` (opencue/skills, `skills/meta/ralph-loop/SKILL.md`) | [ralph-log.md](ralph-log.md) | Feeds the same goal prompt round after round. Each round first reads the files and git history from the last round, then works, commits, and checks the completion promise `DONE`. The loop only stops when every requirement in the goal prompt is truly met. |
| **Gauntlet** | `gauntlet-loop` (`trilwu/gauntlet-loop-skills`, `skills/gauntlet-loop/SKILL.md`) | [gauntlet-log.md](gauntlet-log.md) | Builder makes the real artifact; a fresh critic that never sees the builder's reasoning compares the artifact with the bar (Mouse Manager + Advanced Mouse Manager feature list) and names the **single biggest gap**; the builder fixes it; repeat until every feature passes. |

Ground rules shared by both loops:

1. Do not claim a feature works unless it was tested. Say what was tested and what still needs a real mouse.
2. Commit every round with a clear message on a feature branch, then merge to `main` with a merge commit.
3. The loop log records: round number, what was read, what was done, what the critic said, what was fixed, tests run, commit hash, and the remaining gap.
4. `DONE` is only written in the Ralph log when the feature list is implemented, tested and documented, and remaining hardware checks are clearly listed as manual tests.

The logs themselves (`ralph-log.md`, `gauntlet-log.md`) are maintained by the lead agent.
