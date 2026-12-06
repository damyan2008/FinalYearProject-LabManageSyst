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
