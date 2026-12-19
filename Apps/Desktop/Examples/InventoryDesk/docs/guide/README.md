# InventoryDesk user guide

One short page per task, in the words on the screen. For people who use InventoryDesk, not for developers.

| I want to… | Read |
|---|---|
| Add a product, or change one | [Add a product](add-a-product.md) |
| See what to reorder | [Find low-stock items](find-low-stock-items.md) |
| Record a delivery, or stock taken out | [Receive and issue stock](receive-and-issue-stock.md) |
| Add many products at once from a spreadsheet | [Import products from a CSV file](import-products-from-csv.md) |
| Keep a copy of my data, or go back to one | [Back up and restore](back-up-and-restore.md) |

## Where InventoryDesk keeps your data

Everything is in one folder on your PC: `%LocalAppData%\Contoso\InventoryDesk`. Paste that into the address bar of
File Explorer to open it. It holds:

| What | Where in that folder |
|---|---|
| Your products and stock history | `inventory.db` |
| Your choices, such as **Low stock only** | `usersettings.json` |
| The copies from **Back up now** and the daily backup | `backups\` |
| What the app did, for support | `logs\` |

Only one InventoryDesk can be open at a time. If you start it again while it is open, it says
"InventoryDesk is already open." Press **OK** and use the window that is already open.
