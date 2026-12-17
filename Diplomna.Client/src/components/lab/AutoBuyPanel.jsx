import { useCallback, useEffect, useMemo, useState } from 'react';

import { ApiError } from '../../api/client.js';
import { autoBuyApi } from '../../api/inventoryApi.js';
import { formatRun, scheduleLabel } from '../../utils/autobuy.js';
import Alert from '../Alert.jsx';
import Badge from '../Badge.jsx';
import AutoBuyCalendarModal from './AutoBuyCalendarModal.jsx';
import AutoBuyFormModal from './AutoBuyFormModal.jsx';

const REMOVE_MESSAGES = {
  Removed: (name) => `The autobuy "${name}" was removed.`,
  RemovalRequested: (name) => `Asked the owners and admins to remove "${name}". You'll get a notification when they answer.`,
  RequestWithdrawn: (name) => `Your request for "${name}" was withdrawn.`,
};

/**
 * The autobuy settings of one sector, under the to-buy list. Each setting replaces the worn
 * (not New) pieces of its items every week or month. Owners and admins add and remove settings
 * directly; for members both become a request to them.
 */
export default function AutoBuyPanel({ labId, lab, sectors, openSectorId, version, onChanged }) {
  const [settings, setSettings] = useState(null);
  const [sectorId, setSectorId] = useState(openSectorId ?? sectors[0]?.id ?? null);
  const [dialog, setDialog] = useState(null); // 'add' | 'calendar'
  const [busyId, setBusyId] = useState(null);
  const [error, setError] = useState(null);
  const [success, setSuccess] = useState(null);

  // Follow the sector that is open on the Inventory tab.
  useEffect(() => {
    if (openSectorId) {
      setSectorId(openSectorId);
    }
  }, [openSectorId]);

  // A removed sector falls back to the first one.
  useEffect(() => {
    if (!sectors.some((s) => s.id === sectorId)) {
      setSectorId(sectors[0]?.id ?? null);
    }
  }, [sectors, sectorId]);

  const reload = useCallback(async () => {
    try {
      setSettings(await autoBuyApi.getAll(labId));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not load the autobuy settings.');
      setSettings((current) => current ?? []);
    }
  }, [labId]);

  useEffect(() => {
    reload();
  }, [reload, version]);

  const sector = sectors.find((s) => s.id === sectorId) ?? null;
  const inSector = useMemo(
    () => (settings ?? []).filter((s) => s.sectorId === sectorId),
    [settings, sectorId],
  );

  async function remove(setting) {
    const question = setting.status === 'Pending' && setting.isMine && !lab.canManageAutoBuy
      ? `Withdraw your request for the autobuy "${setting.displayName}"?`
      : setting.status === 'Pending'
        ? `Reject the request for the autobuy "${setting.displayName}"?`
        : setting.removeNeedsApproval
          ? `Ask the owners and admins to remove the autobuy "${setting.displayName}"?`
          : `Remove the autobuy "${setting.displayName}"? Its items won't be replaced any more.`;

    if (!window.confirm(question)) {
      return;
    }

    setBusyId(setting.id);
    setError(null);
    setSuccess(null);
    try {
      const { outcome } = await autoBuyApi.remove(labId, setting.id);
      setSuccess(REMOVE_MESSAGES[outcome]?.(setting.displayName) ?? 'Done.');
      onChanged?.();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reach the server.');
    } finally {
      setBusyId(null);
      await reload();
    }
  }

  function removeLabel(setting) {
    if (setting.status === 'Pending') {
      return lab.canManageAutoBuy ? 'Reject this request' : 'Withdraw the request';
    }
    return setting.removeNeedsApproval ? 'Ask to remove it' : 'Remove';
  }

  return (
    <section className="card to-buy autobuy" aria-labelledby="autobuy-title">
      <div className="card-head">
        <h2 id="autobuy-title">Autobuy</h2>
        <button
          type="button"
          className="btn btn-secondary btn-sm"
          onClick={() => setDialog('calendar')}
          title="Every planned autobuy of this lab, all sectors"
        >
          Calendar
        </button>
      </div>

      {sectors.length === 0 ? (
        <p className="muted to-buy-empty">Add a sector first.</p>
      ) : (
        <>
          <div className="to-buy-filters">
            <div className="form-field">
              <label htmlFor="autobuy-sector">Sector</label>
              <select
                id="autobuy-sector"
                className="select select-block"
                value={sectorId ?? ''}
                onChange={(event) => setSectorId(Number(event.target.value))}
              >
                {sectors.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.name}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <Alert>{error}</Alert>
          <Alert type="success">{success}</Alert>

          {!settings && <p className="muted">Loading...</p>}

          {settings && inSector.length === 0 && (
            <p className="muted to-buy-empty">
              No autobuy for this sector. An autobuy replaces the worn pieces of the items you pick, every week or
              every month.
            </p>
          )}

          {inSector.length > 0 && (
            <ul className="to-buy-list autobuy-list">
              {inSector.map((setting) => (
                <li key={setting.id} className={`autobuy-row ${setting.status === 'Pending' ? 'pending' : ''}`}>
                  <div className="to-buy-text">
                    <span className="to-buy-name">{setting.displayName}</span>
                    <span className="muted small">{scheduleLabel(setting)}</span>
                    {setting.status === 'Active' && setting.nextRunOn && (
                      <span className="muted small">Next: {formatRun(setting.nextRunOn)}</span>
                    )}
                    <span className="autobuy-items small">
                      {setting.items.length === 0
                        ? 'Its items were removed.'
                        : setting.items.map((item) => (
                            <span key={item.itemId} className="autobuy-item-chip" title={itemTitle(item)}>
                              {item.name}
                              {item.dueUnits > 0 && <span className="autobuy-due">{item.dueUnits}</span>}
                            </span>
                          ))}
                    </span>
                    <span className="badge-row">
                      {setting.status === 'Pending' && <Badge tone="mock">Waiting for approval</Badge>}
                      {setting.removalRequested && <Badge tone="danger">Removal requested</Badge>}
                      <span className="muted small">by {setting.isMine ? 'you' : setting.createdByUserName}</span>
                    </span>
                  </div>
                  {setting.canRemove && !(setting.removalRequested && setting.removeNeedsApproval) && (
                    <div className="to-buy-actions">
                      <button
                        type="button"
                        className="icon-only"
                        disabled={busyId !== null}
                        onClick={() => remove(setting)}
                        aria-label={`${removeLabel(setting)}: ${setting.displayName}`}
                        title={removeLabel(setting)}
                      >
                        &times;
                      </button>
                    </div>
                  )}
                </li>
              ))}
            </ul>
          )}

          <div className="to-buy-foot">
            <button type="button" className="btn btn-primary" disabled={!sector} onClick={() => setDialog('add')}>
              + Add autobuy
            </button>
            {!lab.canManageAutoBuy && <span className="muted small">Needs an owner&apos;s or admin&apos;s approval.</span>}
          </div>
        </>
      )}

      {dialog === 'add' && sector && (
        <AutoBuyFormModal
          labId={labId}
          sector={sector}
          canManage={lab.canManageAutoBuy}
          onClose={() => setDialog(null)}
          onCreated={(created) => {
            setDialog(null);
            setError(null);
            setSuccess(
              created.status === 'Active'
                ? `Autobuy "${created.displayName}" added. Next run: ${formatRun(created.nextRunOn)}.`
                : `Request sent. The owners and admins will approve or reject "${created.displayName}".`,
            );
            reload();
            onChanged?.();
          }}
        />
      )}

      {dialog === 'calendar' && (
        <AutoBuyCalendarModal labId={labId} sectors={sectors} onClose={() => setDialog(null)} />
      )}
    </section>
  );
}

function itemTitle(item) {
  const parts = [`${item.totalUnits} piece${item.totalUnits === 1 ? '' : 's'}`];
  if (item.excludedUnits > 0) parts.push(`${item.excludedUnits} unticked`);
  parts.push(item.dueUnits > 0 ? `${item.dueUnits} would be replaced now` : 'nothing to replace right now');
  return parts.join(' · ');
}
