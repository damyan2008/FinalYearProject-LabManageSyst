import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';

import { authApi } from '../api/authApi.js';
import { setUnauthorizedHandler } from '../api/client.js';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  // undefined = still checking the cookie, null = logged out, object = logged in
  const [user, setUser] = useState(undefined);

  useEffect(() => {
    // On startup, ask the backend whether the auth cookie is valid.
    authApi
      .me()
      .then(setUser)
      .catch(() => setUser(null));

    // If any later request gets a 401, the session is gone: show the login page.
    setUnauthorizedHandler(() => setUser(null));
    return () => setUnauthorizedHandler(null);
  }, []);

  const login = useCallback(async (login, password, rememberMe) => {
    const loggedInUser = await authApi.login(login, password, rememberMe);
    setUser(loggedInUser);
  }, []);

  const register = useCallback(async (data) => {
    const newUser = await authApi.register(data);
    setUser(newUser);
  }, []);

  const logout = useCallback(async () => {
    try {
      await authApi.logout();
    } finally {
      setUser(null);
    }
  }, []);

  const value = useMemo(
    () => ({ user, isLoading: user === undefined, login, register, logout, setUser }),
    [user, login, register, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used inside <AuthProvider>.');
  }
  return context;
}
