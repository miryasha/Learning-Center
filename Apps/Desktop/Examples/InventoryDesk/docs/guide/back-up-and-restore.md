# Back up and restore

## Back up

InventoryDesk makes copies of your data by itself:

- **Every day**: when you open the app and the newest copy is more than a day old ("Daily, at start-up").
- **Before an update** that changes how the data is stored ("Before an update").
- **Before a restore**, so a restore can be undone ("Before a restore").

To make a copy now, press **Back up now** at the top right. The line at the bottom of the window says where it was
saved. The newest 10 copies are kept, in the `backups` folder inside `%LocalAppData%\Contoso\InventoryDesk`.
Copy that folder to a USB stick or a network drive now and then: a copy on the same PC does not help if the PC dies.

## Restore

Restore from backup... → select a copy → Restore selected backup → Yes

1. Press **Restore from backup...** at the top right.
2. Select the copy you want to go back to. **Made at** is when it was made; **Why** says what made it.
3. Press **Restore selected backup**. InventoryDesk asks first: press **Yes** to go on, **No** to change nothing.

The screen says "Restored the backup from …" and the name of the copy of your data from just before. Press
**Back to products**: the list shows the data as it was in that backup.

Changed your mind? Restore the newest "Before a restore" copy: that puts your data back as it was.

If the file is damaged or is not an InventoryDesk backup, the screen says so and nothing is changed.

![Choosing a backup to restore](../screenshots/08-restore-choose.png)
