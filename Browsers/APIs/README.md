# Browser APIs

Quick visual references for the browser platform: what each browser API is for, where its code lives (front end, service
worker or back end), and how it connects to the stacks we use.

| Guide | Read | What it covers |
|---|---|---|
| Browser APIs Architecture Guide | [PDF](Browser_APIs_Architecture_Guide.pdf) · [Word](Browser_APIs_Architecture_Guide.docx) | Storage (localStorage, sessionStorage, IndexedDB, Cache Storage, cookies, Storage Buckets), service workers, push notifications, background sync and fetch, caching strategies, the Reporting API and speculation rules. Shows how each one connects to .NET 8, Node.js / Express, React 18 and WebAssembly (Blazor, Rust), with flow diagrams, an integration matrix and decision trees. |

## How to open

Click **PDF** to read a guide right on GitHub. The **Word** file is the source: GitHub can't preview it, so download it to
open in Word.

## Fast lookup

It's built as a reference, so you don't have to read it front to back. Jump to:

- **6.2 Quick Reference Card**: "I want to…" → which API, the front-end code and the back-end code.
- **6.1 Storage decision tree**: cookies, sessionStorage, localStorage, IndexedDB or Cache Storage.
- **Part 4 Integration matrix**: every API by stack, and whether it lives in the UI, the API or both.
- **Part 5 Flows**: offline-first (IndexedDB + background sync), push notifications, caching strategies.

## Adding a guide

Put the Word file in this folder with a PDF export next to it (in Word: **File → Save As → PDF**), and add a row to the
table above. When you change a guide, export the PDF again so the two match. When one topic has several guides, give it its own
subfolder, like the series in [`Azure`](../../Cloud/Azure/).

---
© 2026 Miryasha Asgharpour. Shared under [CC BY-NC 4.0](../../LICENSE): share and adapt it with credit, not for money.
