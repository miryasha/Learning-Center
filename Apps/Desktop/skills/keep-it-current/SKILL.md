---
name: keep-it-current
description: Check whether the course and the example app are still current - .NET release and support dates, NuGet package versions, tools, GitHub Actions - and update them safely and consistently. Use every few months, when a new .NET ships (every November), or when you see error NU1202.
---

# Keep it current

The course teaches facts that age: the .NET version, support dates, package versions, commands. When they go stale, a
learner's commands fail (this happened when .NET 11 shipped: `dotnet add package` started picking EF Core 11, which fails on
.NET 10 with **NU1202**). This skill finds what is out of date and updates the course and the example **together**.

**First report, then change.** Unless the person already said "go ahead", list what you found and what you propose, and
wait for their OK.

## 1. Find what is out of date

**.NET.** Read the official support policy (https://dotnet.microsoft.com/platform/support/policy/dotnet-core) and
https://dotnet.microsoft.com/download/dotnet. Note: the newest **LTS** release and its end-of-support date (LTS releases
ship in November of even years, for 3 years; STS releases ship in odd years, for 2 years). The course teaches the newest
LTS. Compare with `_source/AUTHORING.md` → *Shared facts* → *Platform*.

**Packages in the examples.** In each of `Examples/TimeLog`, `Examples/InventoryDesk` and `Examples/ClinicSuite` (ClinicSuite
keeps every version in one file, `Directory.Packages.props`: change them there):

```
dotnet list package --outdated
dotnet list package --vulnerable
```

`--outdated` shows the newest version, which may be a **new major** (11.x) that does not fit .NET 10. For Microsoft
packages (`Microsoft.EntityFrameworkCore.*`, `Microsoft.Extensions.*`) take the newest **patch of the same major** as the
target framework: look it up on nuget.org (the *Versions* tab) or with
`https://api.nuget.org/v3-flatcontainer/<package id in lower case>/index.json`. Other packages (CommunityToolkit.Mvvm,
Serilog.\*, xunit, FlaUI) follow their own versions: take the newest stable unless its release notes say it needs a newer
.NET.

**Tools.** `dotnet-tools.json`: `dotnet-ef` must match the EF Core version.

**GitHub Actions.** `.github/workflows/ci.yml` uses `actions/checkout@v5`, `actions/setup-dotnet@v5`,
`actions/upload-artifact@v5`. Check each action's page on github.com for a newer major.

## 2. Two kinds of update

| Patch updates (10.0.16 → 10.0.18) | A new LTS (.NET 10 → .NET 12) |
|---|---|
| Security and bug fixes. Do them whenever they appear. | A project in itself. Do it when the new LTS has had its first patches, and well before the old one's end of support. |
| Update every Microsoft package **together** to the same patch, and `dotnet-ef` to match. | Ask the person first. Then: `global.json`, every `TargetFramework`, every Microsoft package to the new major, `dotnet-ef`, CI. |
| Build, test, verify. | Course: `AUTHORING.md` shared facts, then every page that names the version (search `net10`, `.NET 10`, `10.0.*`), then the `$CourseRules` rule *Projects target .NET 10* in `verify.ps1`. Example README. |
| One line in `CHANGELOG.md` → **Changed**. | An ADR in the example (`docs/adr/`) and a CHANGELOG entry. |

## 3. Prove it

1. `skills\tools\verify.cmd`: every check must pass.
2. Try the course's own commands in an empty scratch folder (for example the capstone's milestone 1 and 2): they must work
   exactly as written on the page. This is how the NU1202 problem was found.
3. Report: what was out of date, what you changed (files and versions, old → new), what you did not change and why, and the
   verification result.
