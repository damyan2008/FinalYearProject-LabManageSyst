import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';

import { ApiError } from '../api/client.js';
import { purchasesApi } from '../api/inventoryApi.js';
import { autoBuyRequestsApi, notificationsApi } from '../api/notificationsApi.js';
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

const AUTOBUY_REQUEST_STATUS = {
  Pending: { tone: 'development', label: 'Waiting for an answer' },
  Approved: { tone: 'production', label: 'Approved' },
  Rejected: { tone: 'planned', label: 'Rejected' },
  Cancelled: { tone: 'planned', label: 'Withdrawn' },
};

// Filter chips under the tabs. "Needs action" cuts across the categories.
const ALL = 'all';
const NEEDS_ACTION = 'action';
const FILTERS = [
  { key: ALL, label: 'All', matches: () => true },
  { key: NEEDS_ACTION, label: 'Needs action', matches: (n) => n.needsAction },
  { key: 'purchases', label: 'Purchases', matches: (n) => n.category === 'Purchases' },
  { key: 'autobuy', label: 'Autobuy', matches: (n) => n.category === 'AutoBuy' },
  { key: 'invitations', label: 'Invitations', matches: (n) => n.category === 'Invitations' },
  { key: 'other', label: 'Other', matches: (n) => n.category === 'Other' },
];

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
  // Category and lab filters live in the URL (?filter=autobuy&lab=5) so they survive a refresh.
  const [searchParams, setSearchParams] = useSearchParams();
  const filterKey = FILTERS.some((f) => f.key === searchParams.get('filter')) ? searchParams.get('filter') : ALL;
  const labFilter = searchParams.get('lab') ?? ALL;
  // Read while this tab was open: they stay under "New" until you switch tabs, so nothing jumps away.
  const [readJustNow, setReadJustNow] = useState(() => new Set());
  const [error, setError] = useState(null);
  const [success, setSuccess] = useState(null);
  const [openInvitation, setOpenInvitation] = useState(null);
  const [revertingId, setRevertingId] = useState(null);
  const [answeringId, setAnsweringId] = useState(null); // autobuy request being approved / rejected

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
    const question = purchase.isAutoBuy
      ? 'Revert this autobuy? The new pieces are removed and the replaced pieces come back.'
      : 'Revert this purchase? The bought items go back to the to-buy list.';
    if (!window.confirm(question)) {
      return;
    }

    markRead(notification);
    setError(null);
    setSuccess(null);
    setRevertingId(purchase.id);
    try {
      await purchasesApi.revert(purchase.id);
      setSuccess(purchase.isAutoBuy
        ? 'Autobuy reverted. The replaced pieces are back.'
        : 'Purchase reverted. The items are back on the to-buy list.');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reach the server.');
    } finally {
      setRevertingId(null);
    }
    await reload();
  }

  async function handleAutoBuyAnswer(notification, approve) {
    const request = notification.autoBuyRequest;
    const what = request.type === 'Add' ? 'add' : 'remove';
    if (!approve && !window.confirm(`Reject ${request.requestedByUserName}'s request to ${what} "${request.settingName}"?`)) {
      return;
    }

    markRead(notification);
    setError(null);
    setSuccess(null);
    setAnsweringId(request.id);
    try {
      if (approve) {
        await autoBuyRequestsApi.approve(request.id);
        setSuccess(request.type === 'Add'
          ? `Approved. The autobuy "${request.settingName}" is now active.`
          : `Approved. The autobuy "${request.settingName}" was removed.`);
      } else {
        await autoBuyRequestsApi.reject(request.id);
        setSuccess(`Rejected ${request.requestedByUserName}'s request.`);
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reach the server.');
    } finally {
      setAnsweringId(null);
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
  const inTab = tab === TAB_NEW ? newOnes : readOnes;
  const unreadCount = all.filter((n) => !n.isRead).length;

  // Labs the notifications are about, for the dropdown.
  const labs = useMemo(() => {
    const byId = new Map();
    for (const n of notifications ?? []) {
      if (n.labId != null && !byId.has(n.labId)) byId.set(n.labId, n.labName);
    }
    return [...byId.entries()]
      .map(([id, name]) => ({ id: String(id), name }))
      .sort((a, b) => a.name.localeCompare(b.name));
  }, [notifications]);

  // A lab that no longer has notifications falls back to "All labs".
  const activeLab = labFilter === ALL || labs.some((l) => l.id === labFilter) ? labFilter : ALL;
  const inLab = activeLab === ALL ? inTab : inTab.filter((n) => String(n.labId) === activeLab);
  const activeFilter = FILTERS.find((f) => f.key === filterKey);
  const shown = inLab.filter(activeFilter.matches);
  const isFiltered = filterKey !== ALL || activeLab !== ALL;

  function setFilter(key, value) {
    setSearchParams(
      (current) => {
        const next = new URLSearchParams(current);
        if (value === ALL) {
          next.delete(key);
        } else {
          next.set(key, value);
        }
        return next;
      },
      { replace: true },
    );
  }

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

      {notifications && all.length > 0 && (
        <div className="notification-filters">
          <div className="filter-chips" role="group" aria-label="Show">
            {FILTERS.map((f) => {
              const count = inLab.filter(f.matches).length;
              return (
                <button
                  key={f.key}
                  type="button"
                  className={`filter-chip ${f.key === filterKey ? 'active' : ''} ${
                    f.key === NEEDS_ACTION && count > 0 ? 'attention' : ''
                  }`}
                  aria-pressed={f.key === filterKey}
                  onClick={() => setFilter('filter', f.key)}
                >
                  {f.label}
                  <span className="filter-chip-count">{count}</span>
                </button>
              );
            })}
          </div>
          {labs.length > 1 && (
            <select
              className="select"
              value={activeLab}
              onChange={(event) => setFilter('lab', event.target.value)}
              aria-label="Lab"
            >
              <option value={ALL}>All labs</option>
              {labs.map((lab) => (
                <option key={lab.id} value={lab.id}>
                  {lab.name}
                </option>
              ))}
            </select>
          )}
        </div>
      )}

      {!notifications && !error && <Loading />}
      <Alert>{error}</Alert>
      <Alert type="success">{success}</Alert>

      {notifications && shown.length === 0 && (
        <div className="card empty-state">
          {isFiltered && inTab.length > 0 ? (
            <>
              <p className="muted">Nothing here with these filters.</p>
              <button
                type="button"
                className="btn btn-secondary"
                onClick={() => setSearchParams({}, { replace: true })}
              >
                Show all
              </button>
            </>
          ) : tab === TAB_NEW ? (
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
                isAnswering={answeringId !== null && answeringId === notification.autoBuyRequest?.id}
                onOpen={() => handleOpen(notification)}
                onOpenLab={() => markRead(notification)}
                onRevert={() => handleRevert(notification)}
                onApprove={() => handleAutoBuyAnswer(notification, true)}
                onReject={() => handleAutoBuyAnswer(notification, false)}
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
 * possible) "Revert" on the right side of the card. Autobuy requests carry "Approve" / "Reject"
 * for owners and admins while nobody has answered yet.
 */
function NotificationCard({
  notification,
  isReverting,
  isAnswering,
  onOpen,
  onOpenLab,
  onRevert,
  onApprove,
  onReject,
}) {
  const { purchase, autoBuyRequest } = notification;
  const status =
    (notification.invitation && INVITATION_STATUS[notification.invitation.status]) ??
    (autoBuyRequest && AUTOBUY_REQUEST_STATUS[autoBuyRequest.status]);
  const showRevert = purchase && !purchase.isReverted && purchase.canRevert;
  // Invitations get no "Open lab": the user isn't a member until they accept.
  const labId = notification.category === 'Invitations' ? null : notification.labId;

  return (
    <div className={`notification ${notification.isRead ? '' : 'unread'}`}>
      <button type="button" className="notification-main" onClick={onOpen}>
        <span className="notification-dot" aria-hidden="true" />
        <span className="notification-body">
          <span className="notification-message">{notification.message}</span>
          <span className="notification-meta">
            {timeAgo(notification.createdOn)}
            {notification.labName && <span className="notification-lab">{notification.labName}</span>}
            {status && (
              <Badge tone={status.tone}>
                {status.label}
                {autoBuyRequest?.reviewedByUserName && autoBuyRequest.status !== 'Pending'
                  ? ` by ${autoBuyRequest.reviewedByUserName}`
                  : ''}
              </Badge>
            )}
            {purchase?.isReverted && notification.type === 'Purchase' && (
              <Badge tone="planned">
                Reverted{purchase.revertedByUserName ? ` by ${purchase.revertedByUserName}` : ''}
              </Badge>
            )}
          </span>
        </span>
        {!notification.isRead && <span className="visually-hidden">(unread)</span>}
      </button>

      {labId && (
        <div className="notification-actions">
          <Link to={`/labs/${labId}`} className="btn btn-secondary btn-sm" onClick={onOpenLab}>
            Open lab
          </Link>
          {showRevert && (
            <button type="button" className="btn btn-danger btn-sm" onClick={onRevert} disabled={isReverting}>
              {isReverting ? 'Reverting...' : 'Revert'}
            </button>
          )}
          {autoBuyRequest?.canReview && (
            <>
              <button type="button" className="btn btn-primary btn-sm" onClick={onApprove} disabled={isAnswering}>
                {isAnswering ? 'Saving...' : 'Approve'}
              </button>
              <button type="button" className="btn btn-danger btn-sm" onClick={onReject} disabled={isAnswering}>
                Reject
              </button>
            </>
          )}
        </div>
      )}
    </div>
  );
}
