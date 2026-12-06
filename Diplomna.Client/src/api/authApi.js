import { request } from './client.js';

export const authApi = {
  /** Returns the logged-in user, or throws ApiError(401) if there is no valid cookie. */
  me: () => request('/api/auth/me', { skipUnauthorizedHandler: true }),

  login: (login, password, rememberMe) =>
    request('/api/auth/login', {
      method: 'POST',
      body: { login, password, rememberMe },
      skipUnauthorizedHandler: true,
    }),

  register: (data) => request('/api/auth/register', { method: 'POST', body: data }),

  logout: () => request('/api/auth/logout', { method: 'POST' }),
};
