import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';

import { ApiError } from '../api/client.js';
import { purchasesApi } from '../api/inventoryApi.js';
import { notificationsApi } from '../api/notificationsApi.js';
import Alert from '../components/Alert.jsx';
import Badge from '../components/Badge.jsx';
import InvitationDialog from '../components/InvitationDialog.jsx';
import Loading from '../components/Loading.jsx';
import { useNotifications } from '../context/NotificationsContext.jsx';
import { timeAgo } from '../utils/format.js';

const INVITATION_STATUS = {
  Pending: { tone: 'development', label: 'Pending' },
  Accepted: { tone: 'production', label: 'Accepted' },
  Declined: { tone: 'planned', label: 'Declined' },
  Cancelled: { tone: 'planned', label: 'Cancelled' },
};

const TAB_NEW = 'new';
const TAB_READ = 'read';

// While the page is open the list refreshes itself, so e.g. a Revert button
// disappears once someone edits the bought items.
const REFRESH_INTERVAL_MS = 30_000;

export default function NotificationsPage() {
  const navigate = useNavigate();
  const { refreshUnread, listVersion } = useNotifications();
  const [notifications, setNotifications] = useState(null);
  const [tab, setTab] = useState(TAB_NEW);
  // Read while this tab was open: they stay under "New" until you switch tabs, so nothing jumps away.
  const [readJustNow, setReadJustNow] = useState(() => new Set());
  const [error, setError] = useState(null);
  const [success, setSuccess] = useState(null);
  const [openInvitation, setOpenInvitation] = useState(null);
  const [revertingId, setRevertingId] = useState(null);

  const reload = useCallback(async () => {
    try {
      setNotifications(await notificationsApi.getAll());
      setError(null);
    } catch (err) {
      setError(err.message ?? 'Could not load your notifications.');
    }
    refreshUnread();
  }, [refreshUnread]);

  // listVersion changes when the bell is clicked again, so the list reloads.
  useEffect(() => {
    reload();
  }, [reload, listVersion]);

  useEffect(() => {
    const interval = setInterval(reload, REFRESH_INTERVAL_MS);
    window.addEventListener('focus', reload);
    return () => {
      clearInterval(interval);
      window.removeEventListener('focus', reload);
    };
  }, [reload]);

  function switchTab(next) {
    setTab(next);
    setReadJustNow(new Set());
  }

  function markRead(notification) {
    if (notification.isRead) {
      return;
    }
    setReadJustNow((current) => new Set(current).add(notification.id));
    // Mark it read straight away in the list, then tell the server.
    setNotifications((list) => list.map((n) => (n.id === notification.id ? { ...n, isRead: true } : n)));
    notificationsApi.markAsRead(notification.id).then(refreshUnread).catch(() => {});
  }

  function handleOpen(notification) {
    markRead(notification);
    if (notification.invitation) {
      setOpenInvitation(notification.invitation);
    }
  }

  async function handleRevert(notification) {
    const { purchase } = notification;
    if (!window.confirm('Revert this purchase? The bought items go back to the to-buy list.')) {
      return;
    }

    markRead(notification);
    setError(null);
    setSuccess(null);
    setRevertingId(purchase.id);
    try {
      await purchasesApi.revert(purchase.id);
      setSuccess('Purchase reverted. The items are back on the to-buy list.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reach the server.');
    } finally {
      setRevertingId(null);
    }
    await reload();
  }

  async function handleMarkAllRead() {
    await notificationsApi.markAllAsRead();
    setReadJustNow(new Set());
    await reload();
  }

  const all = notifications ?? [];
  const newOnes = all.filter((n) => !n.isRead || readJustNow.has(n.id));
  const readOnes = all.filter((n) => n.isRead);
  const shown = tab === TAB_NEW ? newOnes : readOnes;
  const unreadCount = all.filter((n) => !n.isRead).length;

  return (
    <div className="container container-narrow">
      <div className="page-header">
        <h1>Notifications</h1>
        {tab === TAB_NEW && unreadCount > 0 && (
          <button type="button" className="btn btn-secondary" onClick={handleMarkAllRead}>
            Mark all as read
          </button>
        )}
      </div>

      <div className="tabs" role="tablist" aria-label="Notifications">
        <button
          type="button"
          role="tab"
          aria-selected={tab === TAB_NEW}
          className={`tab ${tab === TAB_NEW ? 'active' : ''}`}
          onClick={() => switchTab(TAB_NEW)}
        >
          New {unreadCount > 0 && <span className="tab-count">{unreadCount}</span>}
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={tab === TAB_READ}
          className={`tab ${tab === TAB_READ ? 'active' : ''}`}
          onClick={() => switchTab(TAB_READ)}
        >
          Read
        </button>
      </div>

      {!notifications && !error && <Loading />}
      <Alert>{error}</Alert>
      <Alert type="success">{success}</Alert>

      {notifications && shown.length === 0 && (
        <div className="card empty-state">
          {tab === TAB_NEW ? (
            <>
              <h2>All caught up</h2>
              <p className="muted">You have no new notifications.</p>
            </>
          ) : (
            <p className="muted">Notifications you have opened show up here.</p>
          )}
        </div>
      )}

      {shown.length > 0 && (
        <ul className="notification-list" role="tabpanel">
          {shown.map((notification) => (
            <li key={notification.id}>
              <NotificationCard
                notification={notification}
                isReverting={revertingId === notification.purchase?.id}
                onOpen={() => handleOpen(notification)}
                onOpenLab={() => markRead(notification)}
                onRevert={() => handleRevert(notification)}
              />
            </li>
          ))}
        </ul>
      )}

      {openInvitation && (
        <InvitationDialog
          invitation={openInvitation}
          onClose={() => setOpenInvitation(null)}
          onAccepted={(labId) => {
            setOpenInvitation(null);
            refreshUnread();
            navigate(`/labs/${labId}`);
          }}
          onDeclined={() => {
            setOpenInvitation(null);
            reload();
          }}
        />
      )}
    </div>
  );
}

/**
 * One notification. Purchase notifications carry "Open lab" and (only while it is still
 * possible) "Revert" on the right side of the card.
 */
function NotificationCard({ notification, isReverting, onOpen, onOpenLab, onRevert }) {
  const status = notification.invitation && INVITATION_STATUS[notification.invitation.status];
  const { purchase } = notification;
  const showRevert = purchase && !purchase.isReverted && purchase.canRevert;

  return (
    <div className={`notification ${notification.isRead ? '' : 'unread'}`}>
      <button type="button" className="notification-main" onClick={onOpen}>
        <span className="notification-dot" aria-hidden="true" />
        <span className="notification-body">
          <span className="notification-message">{notification.message}</span>
          <span className="notification-meta">
            {timeAgo(notification.createdOn)}
            {status && <Badge tone={status.tone}>{status.label}</Badge>}
            {purchase?.isReverted && notification.type === 'Purchase' && (
              <Badge tone="planned">
                Reverted{purchase.revertedByUserName ? ` by ${purchase.revertedByUserName}` : ''}
              </Badge>
            )}
          </span>
        </span>
        {!notification.isRead && <span className="visually-hidden">(unread)</span>}
      </button>

      {purchase && (
        <div className="notification-actions">
          <Link to={`/labs/${purchase.labId}`} className="btn btn-secondary btn-sm" onClick={onOpenLab}>
            Open lab
          </Link>
          {showRevert && (
            <button type="button" className="btn btn-danger btn-sm" onClick={onRevert} disabled={isReverting}>
              {isReverting ? 'Reverting...' : 'Revert'}
            </button>
          )}
        </div>
      )}
    </div>
  );
}
