---
description: Document, test, commit and push this session's changes
---

Finish this session in this order:

1. **Document**
   - Update the documentation that describes what changed in this session: `GAME_SPEC.md` for product/spec behavior, `components_details.md` for components, `IMPLEMENTATION_PLAN.md` for plan status, and any README section that is now stale.
   - Add or update XML doc comments for new or changed public APIs.
   - Keep edits minimal and consistent with the existing style. Do not rewrite unrelated documentation.

2. **Test**
   - Run `dotnet build ElementalSynthesis.slnx`.
   - Then run `dotnet test ElementalSynthesis.slnx --no-build`.
   - If the build or any test fails, fix the problem and rerun until everything passes. Do not commit with a failing build or failing tests.

3. **Generate a commit message**
   - Review the final diff (`git status`, `git diff`, `git diff --cached`).
   - Write a Conventional Commits message: `type(scope): short summary` (for example `feat(core): normalize compounds after fusion`).
   - Add a short body with the important changes when the summary alone is not enough.

4. **Commit**
   - Stage the files changed in this session, including new files. Leave unrelated, ignored or generated files alone.
   - Commit with the generated message.

5. **Push**
   - Push the current branch with `git push`.
   - If the branch has no upstream, use `git push -u origin <branch>`.

Finally, report the commit hash, the commit message and the push result. If a step cannot be completed (no changes, no remote, authentication failure, or a test that cannot be fixed), stop and explain what is blocking instead of forcing the commit or push.
