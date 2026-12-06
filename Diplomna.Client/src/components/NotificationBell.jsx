import { NavLink } from 'react-router-dom';

import { useNotifications } from '../context/NotificationsContext.jsx';

export default function NotificationBell() {
  const { unreadCount, refreshUnread, requestListRefresh } = useNotifications();
  const label = unreadCount > 0 ? `Notifications (${unreadCount} unread)` : 'Notifications';

  // Clicking the bell again while already on the notifications page reloads the list.
  function handleClick() {
    requestListRefresh();
    refreshUnread();
  }

  return (
    <NavLink to="/notifications" className="icon-button" aria-label={label} title={label} onClick={handleClick}>
      <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" strokeWidth="2"
        strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
        <path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9" />
        <path d="M10.3 21a1.94 1.94 0 0 0 3.4 0" />
      </svg>
      {unreadCount > 0 && <span className="icon-button-count">{unreadCount > 99 ? '99+' : unreadCount}</span>}
    </NavLink>
  );
}
