# port

## Commits

- Commit messages follow the `commit` skill (Conventional Commits).
- Subjects take no scope (`type: summary`), except `chore(deps)` for dependency updates.
- `.githooks/pre-commit` formats the staged C#, project and XAML files with CSharpier and only checks those with unstaged changes. CI fails on unformatted files. Enable the hook once per clone with `git config core.hooksPath .githooks`.

## Releases

- Releases follow the `release` skill.
  The workflows take the version from the tag, so a release needs no commit.
