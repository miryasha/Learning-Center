# 1. WPF with MVVM

- **Status:** Accepted
- **Date:** 2026-12-18

## Context

InventoryDesk is a Windows-only business app for a few staff: forms, grids and rules. The team knows C#. We need screens
that can be tested without clicking through them, and a technology that will still be supported for years.

## Decision

We build the UI with **WPF** on .NET 10 (LTS), using **MVVM** with **CommunityToolkit.Mvvm**. Each screen's ViewModel is its
controller: it holds the fields and commands and calls services in Core. Code-behind only sets up the View. ViewModels use no
WPF types (an architecture test checks this).

## Consequences

- ViewModels are plain classes, tested with xUnit and fakes, without a window.
- Navigation goes through `INavigationService`; a `DataTemplate` maps each ViewModel to its View.
- WPF looks dated out of the box, so the look lives in `Resources/Styles.xaml`, one place.
- WinUI 3 was the other option. If we ever need its newer controls, ViewModels and Core move over unchanged; only Views are
  rewritten. That would be a new ADR.
