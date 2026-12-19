## What changed and why

<!-- One or two sentences. Link the issue: "Fixes #12" closes it when this merges into the default branch. -->

## How I tested it

- [ ] `dotnet build` has zero warnings
- [ ] `dotnet test` passes (including the UI tests, if screens changed)
- [ ] I ran the app and tried the change by hand

## Checklist

- [ ] New or changed rules have tests named for the behavior they prove
- [ ] No business rule in a ViewModel or View; no database code outside `Services/` and `Data/`
- [ ] Model changed? A migration is included (`MigrationTests` checks)
- [ ] `CHANGELOG.md` updated under **Unreleased**
- [ ] README updated if how to run, test or release changed
