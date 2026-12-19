## What changed and why

<!-- One or two sentences. Link the issue: "Fixes #12" closes it when this merges into the default branch. -->

## How I tested it

- [ ] `dotnet build` has zero warnings
- [ ] `dotnet test` passes (including the UI tests, if screens or endpoints changed)
- [ ] I ran the API and the desktop app and tried the change by hand

## Checklist

- [ ] New or changed rules have tests named for the behavior they prove
- [ ] Business rules are in the Domain or a server-side Service; none in a controller, a ViewModel or a View
- [ ] No module references another module; the desktop does not reference a server project (`ArchitectureTests` checks)
- [ ] Contracts changed? The desktop and the API change in this same pull request, and old desktops still work or the release notes say they must update
- [ ] Model changed? A migration is included (`MigrationTests` checks), and it is safe to run while old versions are still connected
- [ ] `CHANGELOG.md` updated under **Unreleased**
- [ ] README, an ADR or a runbook updated if how to run, test or release changed, or a big decision was made
