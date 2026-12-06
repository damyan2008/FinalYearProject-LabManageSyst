import { request } from './client.js';

export const accountApi = {
  getProfile: () => request('/api/account/profile'),

  updateProfile: (data) => request('/api/account/profile', { method: 'PUT', body: data }),

  changePassword: (data) => request('/api/account/password', { method: 'PUT', body: data }),
};
