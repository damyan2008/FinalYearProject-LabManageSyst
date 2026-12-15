// The "Updates" section on the About page.
// Add new entries at the TOP. This is plain text kept in the code, nothing is stored in the database.

const updates = [
  {
    version: 'v0.4',
    date: '2026-12-15',
    title: 'Import a to-buy list from a spreadsheet',
    items: [
      'Drop a spreadsheet anywhere on a sector\'s page (or use "Import file") to add its rows to that sector\'s to-buy list.',
      'Works with CSV, Excel (.xlsx, .xls) and OpenDocument (.ods). Columns: Name, Price, Description, Brand, ImgURL.',
      'Image links are downloaded and stored with the item. Rows with problems are skipped and listed by row number.',
      'An import report lists what was added, which rows were not added (and why), and warnings such as ignored columns, a missing Price column or sheets that were not read.',
      'The same picture is stored only once, however many times it is uploaded or imported.',
      'Items and to-buy entries now have an optional brand.',
    ],
  },
  {
    version: 'v0.3',
    date: '2026-12-06',
    title: 'Sectors, items and the to-buy list',
    items: [
      'Labs are split into sectors. Owners and admins add and remove them.',
      'Items show as cards with a photo, quantity, description and condition (New, Good, Bad, Broken, Unusable).',
      'Every piece of an item has its own condition. Broken and Unusable pieces stay listed but are not counted.',
      'Add items straight to a sector or to the to-buy list, with an image upload.',
      'To-buy list next to every lab page: filter by sector, search by name, tick entries to add up the price, buy one or all ticked.',
      'After buying, you and the lab admins get a notification with a Revert button.',
      'Leave a lab, and owners can delete a lab.',
      'Clicking the bell again on the notifications page refreshes the list.',
      'Notifications are split into New and Read.',
      'Reverting a purchase notifies the buyer and the lab owners.',
      'Delete single pieces of an item (in restricted labs only owners and admins can).',
    ],
  },
  {
    version: 'v0.2',
    date: '2026-12-06',
    title: 'Labs, members and invitations',
    items: [
      'Create your own labs (restricted or unrestricted).',
      'Invite people by username, with suggestions while you type.',
      'Roles inside a lab: Owner, Admin and Member.',
      'Notifications: accept or decline lab invitations.',
      'New look and this About page.',
    ],
  },
  {
    version: 'v0.1',
    date: '2026-12-06',
    title: 'Accounts',
    items: [
      'Register and log in.',
      'Profile page and account settings (name, username, email, password).',
    ],
  },
];

export default updates;
