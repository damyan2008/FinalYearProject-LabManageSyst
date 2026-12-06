import { request } from './client.js';

export const notificationsApi = {
  getAll: () => request('/api/notifications'),

  /** Returns { count }. */
  getUnreadCount: () => request('/api/notifications/unread-count'),

  markAsRead: (id) => request(`/api/notifications/${id}/read`, { method: 'POST' }),

  markAllAsRead: () => request('/api/notifications/read-all', { method: 'POST' }),
};

export const invitationsApi = {
  /** Returns { labId }. */
  accept: (id) => request(`/api/invitations/${id}/accept`, { method: 'POST' }),

  decline: (id) => request(`/api/invitations/${id}/decline`, { method: 'POST' }),
};
