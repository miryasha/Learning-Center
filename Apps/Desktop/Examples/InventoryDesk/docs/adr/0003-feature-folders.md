# 3. Organize App and Core by feature

- **Status:** Accepted
- **Date:** 2026-12-18

## Context

Folders by kind (`Views/`, `ViewModels/`, `Services/`) scatter one change across many folders: changing the product editor
touches three of them. As features grow, each kind-folder becomes a long list of unrelated files.

## Decision

In **App** and **Core**, one folder per feature: `Products/`, `Stock/` (and `Suppliers/` when it is built). A feature's View,
ViewModel, entity, rules and interfaces sit in its folders. Things every feature shares stay small: `Core/Common`,
`App/Shell`, `App/Navigation`, `App/Services`. **Data** is small, so it stays organized by kind (`Configurations/`,
`Repositories/`, `Migrations/`), with one file per feature in each.

## Consequences

- A change to one feature usually touches one folder in App and one in Core.
- Deleting a feature means deleting its folders.
- If `Core/Common` grows, a feature is hiding in it: give it its own folder.
