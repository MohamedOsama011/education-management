## Scope

<!-- One or two sentences: what changes and why. Link the spec directory this serves. -->

- Spec: `specs/NNN-…/`
- Affected modules/boundaries:

## Verification evidence

<!-- Paste exact commands and observed results. Do not paste credentials. -->

- [ ] `dotnet build EducationManagement.sln --no-restore -warnaserror` — result:
- [ ] `dotnet format EducationManagement.sln --verify-no-changes --no-restore` — result:
- [ ] `dotnet test EducationManagement.sln --no-build` — result:
- [ ] `npm run build` and `npm test -- --watch=false` in `frontend/` — result:
- [ ] Manual/quickstart steps executed, if behavior changed:

## Constitution and governance checks

- [ ] Changes honor module ownership in `docs/architecture/MODULE-OWNERSHIP-MAP.md`; no new cross-module dependency without an approved decision.
- [ ] No deferred or legally blocked feature is implemented (`docs/governance/DEFERRED-AND-LEGAL.md`); migrations (if any) are per-module, applied only by the deployment-time migration runner per `DEF-T13` / `DEF-15` (never at API startup, no `EnsureCreated`/runtime DDL); no MediatR while `ADR-002` remains unresolved, and no seed/business entity outside its approved spec.
- [ ] Tenant isolation, audit, and least-privilege rules from the constitution are preserved.
- [ ] Approved decisions were propagated to every affected document; no document silently overrides another.

## Security and data hygiene

- [ ] No credential, connection string, token, or `.env` value is committed.
- [ ] No personal data and no real children's/student data is included; samples are synthetic.
- [ ] Logs and error responses leak no exception details, SQL, or credentials.

## Reviewer notes

<!-- Anything a reviewer should look at first, plus known gaps or follow-ups. -->
