import { request } from './client.js';

export const labsApi = {
  getMine: () => request('/api/labs'),

  /** Returns { id } of the new lab. */
  create: (data) => request('/api/labs', { method: 'POST', body: data }),

  get: (labId) => request(`/api/labs/${labId}`),

  /** Username suggestions for the invite box (only users who can still be invited). */
  searchInvitable: (labId, query) =>
    request(`/api/labs/${labId}/invitable-users?query=${encodeURIComponent(query)}`),

  invite: (labId, userName) =>
    request(`/api/labs/${labId}/invitations`, { method: 'POST', body: { userName } }),

  cancelInvitation: (labId, invitationId) =>
    request(`/api/labs/${labId}/invitations/${invitationId}`, { method: 'DELETE' }),

  changeRole: (labId, userId, role) =>
    request(`/api/labs/${labId}/members/${encodeURIComponent(userId)}/role`, {
      method: 'PUT',
      body: { role },
    }),

  removeMember: (labId, userId) =>
    request(`/api/labs/${labId}/members/${encodeURIComponent(userId)}`, { method: 'DELETE' }),

  leave: (labId) => request(`/api/labs/${labId}/leave`, { method: 'POST' }),

  /** Owners only. The lab is soft-deleted (kept in the database, hidden everywhere). */
  delete: (labId) => request(`/api/labs/${labId}`, { method: 'DELETE' }),
};
