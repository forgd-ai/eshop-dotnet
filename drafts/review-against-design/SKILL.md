---
name: review-against-design
description: Review the branch's diff since main against a design doc (path given as the argument). Checks each numbered rule (R1, R2, ...) is implemented and tested, lists out-of-scope changes, broken CLAUDE.md conventions and CLAUDE.md lines made untrue, and ends with DONE or a numbered list of Important items. Read-only.
---

# Review against design

Review the changes on this branch since `main` against the design doc at the given path. If no path is given or the file doesn't exist, stop and ask. Don't change any files.

## Steps

1. Read the design doc, `CLAUDE.md` (root and `.claude/`), and `git diff main` (start with `--stat`).
2. For each rule R1, R2 and so on: is it implemented (name the file and member), and which test proves it (name the file and method)? Check each clause of a rule separately. A rule tested only in part counts as not tested, even if the doc's own test table left the gap.
3. List every change in the diff that the doc didn't ask for: compare changed files with its scope table, contract and out-of-scope list.
4. List anything in the diff that breaks a convention in `CLAUDE.md`, including a missing `docs/decisions/` record for a weighty decision (say this one is a judgement call).
5. Quote each `CLAUDE.md` line this branch has made untrue, and say why.
6. Run the build, format and test commands from `CLAUDE.md`, unless an app you didn't start is running. Then don't stop it or build; say you skipped them. Report only results you saw.

## Classifying findings

Important means: a rule not implemented or not tested, a change outside the doc's scope, or a broken convention. Everything else is a nit: report three at most.

## Output

1. What was run, and what wasn't and why.
2. A table: Rule | Implemented? | Test that proves it.
3. Changes the doc didn't ask for.
4. Broken conventions.
5. `CLAUDE.md` lines now untrue.
6. Nits (three at most).
7. End with `DONE` if nothing Important is left, or a numbered list of the Important items.
