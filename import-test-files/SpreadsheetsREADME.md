# Import test files

Drop these on a sector's Inventory page to test the to-buy import. Expected results:

| File | Expected result |
|---|---|
| `invalid-rows.xlsx` | **9 items added, 7 rows not added, 8 warnings** (details below). |
| `no-price-column.csv` | 2 items added at price 0, plus a warning that there is no Price column. |
| `title-row-above-header.csv` | Whole file rejected: row 1 ("Lab order December") is read as the column names, so no Name column is found. |
| `not-a-spreadsheet.xlsx` | Whole file rejected: it can't be read as a spreadsheet. |

## invalid-rows.xlsx, row by row

| Row | What's wrong | Result |
|---|---|---|
| 2 | Nothing (quantity 2) | Added with the Beaker image |
| 3 | Empty name | Not added |
| 4 | Price "abc" | Not added |
| 5 | Price -2 | Not added |
| 6 | Empty price | Added at price 0, warning |
| 7 | Quantity 2.5 | Not added |
| 8 | Quantity 900 | Not added |
| 9 | Name longer than 100 characters | Not added |
| 10 | Brand longer than 100 characters | Not added |
| 11 | Image link starts with ftp:// | Added without an image, warning |
| 12 | Image link to localhost | Added without an image, warning (private address) |
| 13 | Image link gives 404 | Added without an image, warning |
| 14 | Image link is a web page | Added without an image, warning (not an image) |
| 15 | Same image link as row 2 | Added; the image is downloaded once and both rows share it |
| 16 | Price "12,50 лв." | Added at 12.50 |
| 17 | Empty row | Ignored |
| 18 | Price "$4.99", quantity 3 | Added at 4.99 |

Warnings about the whole file:
- Column I is a second Price column, so it is ignored (column B is used).
- Columns "Supplier" (G) and "Notes" (H) aren't recognized, so they are ignored.
- The sheet "Old prices" has data but isn't read (only the first sheet is). The empty "Sheet3" doesn't get a warning.

The Beaker image link is the same as in `example-to-buy-list.xlsx`, so after importing both files, `Diplomna.API/uploads` holds only one copy of that picture.
