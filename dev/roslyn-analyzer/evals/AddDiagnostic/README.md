# add-diagnostic evals

Five prompts against three generated repositories.
See `../README.md` for how a run is created, handed to an agent, and graded; this file is only about what these particular evals are trying to find out.

## The fixtures

The skill works on one layout and stops on anything else, so there are two repositories that have the layout and one that departs from it.

| Fixture | Prefix | What it makes the workflow do |
|---------|--------|-------------------------------|
| `mature` | `ACM` | The main path: existing category numbers, a categories class, resx in two cultures, release tracking, rule pages with an index. Its code-fix project has no reference back to the analyzer, and has to stay that way. |
| `greenfield` | none | Nothing exists yet but an analyzer that reports nothing and the package reference the layout requires. Every "create it when missing" branch runs. |
| `literal` | `NWD` | Descriptors that pass literal strings: a deviation that the helper tool does not see, so the skill has to notice it while reading the code. |

On the last one, the right outcome is an unchanged repository and a report that names what does not fit.

All of them start with **zero** build warnings.
That is what makes the `build` assertion meaningful: a warning after the agent's edits is one the agent introduced.
Keeping it that way is a constraint on changes to the fixtures.

None of them registers `AnalyzerReleases.*.md` as an `AdditionalFiles` item, because none of them has to: `Microsoft.CodeAnalysis.Analyzers` ships a targets file that adds both, conditioned on the files existing in the project directory.
That is why Step 5 can create the pair and get RS2000 out of the very next build without touching the project file, and it is worth knowing before "the csproj was never updated" gets written down as a finding.

## What the assertions deliberately do not cover

Wording is left to human review.
Whether a title reads well, whether a message's placeholders are the right ones, whether the Japanese resx is a translation rather than a copy of the English — a regex that tried to decide those would fail on good output as readily as on bad.
Read `outputs/report.md` and the diff.

The `build` assertion compares how many times each warning code appears, not the warnings themselves.
A new warning that shares a code with one the agent fixed in the same run therefore cancels out.
Both are visible in `build.log`.
