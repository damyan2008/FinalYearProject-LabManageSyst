import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';

import { notificationsApi } from '../api/notificationsApi.js';
import { useAuth } from './AuthContext.jsx';

const NotificationsContext = createContext(null);

// How often the bell checks for new notifications while the user is logged in.
const POLL_INTERVAL_MS = 30_000;

export function NotificationsProvider({ children }) {
  const { user } = useAuth();
  const [unreadCount, setUnreadCount] = useState(0);

  // Goes up every time someone asks for a fresh list (e.g. the bell is clicked while
  // the notifications page is already open). The page reloads when it changes.
  const [listVersion, setListVersion] = useState(0);
  const requestListRefresh = useCallback(() => setListVersion((v) => v + 1), []);

  const refreshUnread = useCallback(async () => {
    try {
      const { count } = await notificationsApi.getUnreadCount();
      setUnreadCount(count);
    } catch {
      // Not critical: the bell just keeps its old number.
    }
  }, []);

  useEffect(() => {
    if (!user) {
      setUnreadCount(0);
      return undefined;
    }

    refreshUnread();
    const interval = setInterval(refreshUnread, POLL_INTERVAL_MS);
    window.addEventListener('focus', refreshUnread);

    return () => {
      clearInterval(interval);
      window.removeEventListener('focus', refreshUnread);
    };
  }, [user, refreshUnread]);

  const value = useMemo(
    () => ({ unreadCount, refreshUnread, listVersion, requestListRefresh }),
    [unreadCount, refreshUnread, listVersion, requestListRefresh],
  );

  return <NotificationsContext.Provider value={value}>{children}</NotificationsContext.Provider>;
}

export function useNotifications() {
  const context = useContext(NotificationsContext);
  if (!context) {
    throw new Error('useNotifications must be used inside <NotificationsProvider>.');
  }
  return context;
}
