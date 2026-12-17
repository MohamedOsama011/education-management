# Contributing

This repository follows **GitHub Flow** with **Conventional Commits**. Both were
confirmed during Sprint 1 clarification and are binding for every change
(`specs/001-solution-foundation/research.md` §R15).

Before changing product, domain, data, or architecture behavior, read the
precedence rules in [`AGENTS.md`](AGENTS.md). Source-of-truth documents are not
edited without explicit approval.

## Branches

- Branch from `main` and keep the branch short-lived.
- Name the branch `NNN-short-name`, where `NNN` is the spec directory number and
  `short-name` is a kebab-case summary that matches the change:
  - `001-solution-foundation`
  - `002-tenant-onboarding`
- `main` is protected; direct pushes are not part of the workflow.
- Rebase or merge `main` into the branch before requesting review; do not merge a
  branch that is behind `main`.

## Commits

Use `type(scope): summary` in the imperative mood, lowercase, no trailing period,
and keep the summary under 72 characters. Add a body when the change needs
context or records a decision.

Allowed types:

| Type | Use for |
| :--- | :--- |
| `feat` | New capability visible to a user or another module |
| `fix` | Correction of a defect |
| `docs` | Documentation only |
| `test` | Tests only |
| `refactor` | Structural change without behavior change |
| `build` | Build, dependency, or tooling configuration |
| `ci` | Pipeline configuration |
| `chore` | Repository housekeeping |
| `perf` | Performance work |

Common scopes: `api`, `bb` (BuildingBlocks), `identity`, `tenant`, `academic`,
`scheduling`, `attendance`, `payments`, `platform`, `frontend`, `ci`, `docs`,
`specs`, `repo`. Use a module or area name that makes the affected boundary
obvious.

Examples:

```
feat(api): map readiness probe inside the versioned route group
test(attendance): cover duplicate QR scans on an open session
ci: restore NuGet packages in locked mode
docs(specs): record Sprint 1 quickstart evidence
```

Breaking changes use `!` after the type/scope and a `BREAKING CHANGE:` footer.
Do not reference secrets, credentials, personal data, or real student records in
commit messages.

## Pull requests

- One logical change per pull request; keep unrelated refactors out.
- Fill in `.github/pull_request_template.md` — scope, verification evidence, and
  the constitution/security checklist.
- Link the spec directory the change serves (for example
  `specs/001-solution-foundation/`).
- Required checks must be green before merge:
  - **Backend (build, format, tests)**
  - **Frontend (build, unit tests)**
- Merging uses **squash merge**; the squashed commit subject must remain a valid
  Conventional Commit. Delete the branch after merge.
- Review expectations: at least one approval from a reviewer who did not author
  the change. Reviewers check module-boundary rules, deferred/legal gates, and
  whether the change silently alters an approved decision. A change that
  implements a deferred or legally blocked feature is rejected regardless of
  test status.

## Protected `main`

Branch protection is a repository setting, not a committed file, so it cannot be
version-controlled. It is applied to `main` and must stay in place:

- Require status checks to pass before merging, and select both CI check names
  listed above.
- Require branches to be up to date before merging.
- Require conversation resolution before merging.
- Require linear history; block force pushes and deletions.
- Allow squash merging only, so the history stays linear; delete the branch after
  merge.

Review is a team policy: at least one approval from a reviewer who did not author
the change. It is **not** yet enforced by the protection rule because the
repository currently has a single maintainer and GitHub does not count
self-approval; add `required_pull_request_reviews` as soon as a second reviewer
has write access.

With the GitHub CLI the same intent is:

```bash
gh api --method PUT repos/{owner}/{repo}/branches/main/protection \
  --field required_status_checks='{"strict":true,"contexts":["Backend (build, format, tests)","Frontend (build, unit tests)"]}' \
  --field enforce_admins=true \
  --field restrictions=null \
  --field required_conversation_resolution=true \
  --field required_linear_history=true \
  --field allow_force_pushes=false \
  --field allow_deletions=false

gh api --method PATCH repos/{owner}/{repo} \
  --field allow_squash_merge=true \
  --field allow_merge_commit=false \
  --field allow_rebase_merge=false \
  --field delete_branch_on_merge=true
```

Repository administrators must verify the check names after the first workflow
run, because GitHub reports them exactly as the job `name:` values in
`.github/workflows/ci.yml`.

## Local verification before opening a pull request

Run the same gates CI runs (see [`README.md`](README.md) for prerequisites):

```powershell
cd backend
dotnet restore EducationManagement.sln --locked-mode
dotnet build EducationManagement.sln --no-restore -warnaserror
dotnet format EducationManagement.sln --verify-no-changes --no-restore
$env:ConnectionStrings__Test = "Host=localhost;Port=<POSTGRES_PORT>;Database=education_management_test;Username=<user>;Password=<password>"
dotnet test EducationManagement.sln --no-build

cd ..\frontend
npm ci
npm run build
npm test -- --watch=false
```

The integration tests need the `education_management_test` database created by
`docker/postgres/init/01-databases.sql`. They never fall back to the application
database and never contain a credential.

## Convention check

The committed history was checked against the rules above on 2026-12-16:

```powershell
$pattern = '^(feat|fix|docs|test|refactor|build|ci|chore|perf)(\([a-z0-9-]+\))?!?: .{1,72}$'
git log --format='%s' main | Where-Object { $_ -notmatch $pattern }
```

Observed subjects:

```
feat(repo): implement Sprint 1 solution foundation
docs(repo): record Spec Kit adoption and Sprint 1 planning state
docs(specs): add Sprint 1 solution foundation specification, plan, and tasks
chore(speckit): add Spec Kit 1.5.0 tooling and OpenCode integration
first commit
```

The only non-conforming subject is `first commit`, the Sprint 0 baseline that
predates this convention. It is treated as grandfathered and is not rewritten.
Every commit after it conforms; re-run the command before opening a pull request
and amend a non-conforming subject.

## Repository hygiene

- Text files are normalized to LF through `.gitattributes`; keep `*.sh`,
  `Dockerfile`, `compose.yaml`, and `.env` files LF, and never commit a `.env`.
- `.env.example` holds placeholders only.
- Never commit `bin/`, `obj/`, `node_modules/`, `coverage/`, `TestResults/`,
  local secret files, or any real children's data.
