# Import products from a CSV file

Products → Import CSV... → Browse... → Import → read the rows not imported

## Prepare the file

In Excel (or any spreadsheet), make four columns with exactly these names in the first row, then one product per row:

```
Sku,Name,Quantity,ReorderLevel
AB-100,Hex bolt M8,240,50
CD-031,"Cable tie, 200 mm",900,200
```

Save it as **CSV (Comma delimited)**. A name that contains a comma is put in double quotes; Excel does that for you.

If the import says "The first line must be the column names…" although they are there, your Excel saved semicolons
instead of commas (it does in countries that write decimals with a comma). Open the file in Notepad, replace every `;` with `,`, save, and import again.

## Import it

1. On the **Products** screen, press **Import CSV...**.
2. Press **Browse...** and choose the file (or type its full path in **File**).
3. Press **Import**. The bar shows how far it is. **Cancel** stops it; the products imported before you pressed it are kept.

When it finishes, the screen says how many products were imported. Each row that was not imported is listed under
**Rows not imported**, with its line number in the file and the reason, for example "SKU AB-100 is already used." or
"Quantity "many" is not a whole number.". Fix those rows and import just them again.

Press **Back to products** to see the new products in the list.

![An import with two rows not imported](../screenshots/07-import-result.png)
