import { request } from './client.js';

// Everything inside a lab: sectors, their items, the to-buy list and purchases.

export const sectorsApi = {
  getAll: (labId) => request(`/api/labs/${labId}/sectors`),

  create: (labId, data) => request(`/api/labs/${labId}/sectors`, { method: 'POST', body: data }),

  /** Soft delete: the sector, its items and its to-buy entries are hidden. */
  remove: (labId, sectorId) => request(`/api/labs/${labId}/sectors/${sectorId}`, { method: 'DELETE' }),

  getItems: (labId, sectorId) => request(`/api/labs/${labId}/sectors/${sectorId}/items`),
};

export const itemsApi = {
  /** Adds straight to a sector. Same name in the same sector = more units of that item. */
  add: (labId, data) => request(`/api/labs/${labId}/items`, { method: 'POST', body: data }),

  get: (labId, itemId) => request(`/api/labs/${labId}/items/${itemId}`),

  changeUnitCondition: (labId, itemId, unitId, condition) =>
    request(`/api/labs/${labId}/items/${itemId}/units/${unitId}/condition`, {
      method: 'PUT',
      body: { condition },
    }),

  /** Deletes one piece. Returns { itemRemoved } (true when it was the item's last piece). */
  deleteUnit: (labId, itemId, unitId) =>
    request(`/api/labs/${labId}/items/${itemId}/units/${unitId}`, { method: 'DELETE' }),
};

export const toBuyApi = {
  getAll: (labId) => request(`/api/labs/${labId}/to-buy`),

  add: (labId, data) => request(`/api/labs/${labId}/to-buy`, { method: 'POST', body: data }),

  /**
   * Adds every row of a spreadsheet (Name, Price, Description, Brand, ImgURL) to a sector's to-buy list.
   * Returns { addedCount, sectorName, skippedRows: [{ row, message }], warnings: [{ row, message }] }.
   */
  importFile: (labId, sectorId, file) => {
    const formData = new FormData();
    formData.append('sectorId', String(sectorId));
    formData.append('file', file);
    return request(`/api/labs/${labId}/to-buy/import`, { method: 'POST', formData });
  },

  /** Takes an entry off the list without buying it. */
  remove: (labId, entryId) => request(`/api/labs/${labId}/to-buy/${entryId}`, { method: 'DELETE' }),

  /** Buys the given entries: they move into their sectors' items. */
  buy: (labId, entryIds) => request(`/api/labs/${labId}/to-buy/buy`, { method: 'POST', body: { entryIds } }),
};

export const purchasesApi = {
  revert: (purchaseId) => request(`/api/purchases/${purchaseId}/revert`, { method: 'POST' }),
};

export const uploadsApi = {
  /** Returns { url } of the stored image. */
  uploadImage: (file) => {
    const formData = new FormData();
    formData.append('file', file);
    return request('/api/uploads/images', { method: 'POST', formData });
  },
};

export const autoBuyApi = {
  /** Active and pending autobuy settings of every sector of the lab. */
  getAll: (labId) => request(`/api/labs/${labId}/autobuy`),

  /** Planned runs between two moments (Date objects), every sector. At most 62 days. */
  getCalendar: (labId, from, to) =>
    request(
      `/api/labs/${labId}/autobuy/calendar?from=${encodeURIComponent(from.toISOString())}` +
        `&to=${encodeURIComponent(to.toISOString())}`,
    ),

  /** The sector's items with their pieces, for the "Add autobuy" form. */
  getItemOptions: (labId, sectorId) => request(`/api/labs/${labId}/autobuy/sectors/${sectorId}/items`),

  /** Active right away for owners/admins; for members it becomes a request to them. */
  create: (labId, data) => request(`/api/labs/${labId}/autobuy`, { method: 'POST', body: data }),

  /** Returns { outcome: 'Removed' | 'RemovalRequested' | 'RequestWithdrawn' }. */
  remove: (labId, settingId) => request(`/api/labs/${labId}/autobuy/${settingId}`, { method: 'DELETE' }),
};
