import { useCallback, useEffect, useMemo, useState } from 'react';

import { ApiError } from '../../api/client.js';
import { toBuyApi } from '../../api/inventoryApi.js';
import { formatPrice } from '../../utils/format.js';
import Alert from '../Alert.jsx';
import Autocomplete from '../Autocomplete.jsx';
import ItemImage from '../ItemImage.jsx';

const ALL_SECTORS = 'all';
const MAX_SUGGESTIONS = 8;

/**
 * The lab's to-buy list. Filter by sector, search by name, tick entries to add up their price,
 * buy one entry or all ticked ones. Bought entries move into their sector's items.
 */
export default function ToBuyPanel({ labId, sectors, version, onBought, onRemoved }) {
  const [entries, setEntries] = useState(null);
  const [sectorFilter, setSectorFilter] = useState(ALL_SECTORS);
  const [search, setSearch] = useState('');
  const [selectedIds, setSelectedIds] = useState(() => new Set());
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState(null);
  const [success, setSuccess] = useState(null);

  const reload = useCallback(async () => {
    try {
      const list = await toBuyApi.getAll(labId);
      setEntries(list);
      // Forget ticks on entries that are gone (bought or removed by someone else).
      setSelectedIds((current) => new Set(list.filter((e) => current.has(e.id)).map((e) => e.id)));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not load the to-buy list.');
      setEntries((current) => current ?? []);
    }
  }, [labId]);

  useEffect(() => {
    reload();
  }, [reload, version]);

  // A removed sector disappears from the filter; fall back to "All sectors".
  useEffect(() => {
    if (sectorFilter !== ALL_SECTORS && !sectors.some((s) => String(s.id) === sectorFilter)) {
      setSectorFilter(ALL_SECTORS);
    }
  }, [sectors, sectorFilter]);

  // Entries of the chosen sector (or all).
  const inSector = useMemo(
    () => (entries ?? []).filter((e) => sectorFilter === ALL_SECTORS || String(e.sectorId) === sectorFilter),
    [entries, sectorFilter],
  );

  // Name suggestions come only from the chosen sector, like the invite box suggests usernames.
  const suggestions = useMemo(() => {
    const query = search.trim().toLowerCase();
    if (!query) {
      return [];
    }
    const names = [...new Set(inSector.map((e) => e.name))];
    return names.filter((name) => name.toLowerCase().includes(query)).slice(0, MAX_SUGGESTIONS);
  }, [inSector, search]);

  const visible = useMemo(() => {
    const query = search.trim().toLowerCase();
    return query ? inSector.filter((e) => e.name.toLowerCase().includes(query)) : inSector;
  }, [inSector, search]);

  // Only ticked entries that are currently shown count (and get bought).
  const selectedVisible = visible.filter((e) => selectedIds.has(e.id));
  const totalEntries = selectedVisible.length > 0 ? selectedVisible : visible;
  const total = totalEntries.reduce((sum, e) => sum + e.totalPrice, 0);
  const allVisibleSelected = visible.length > 0 && selectedVisible.length === visible.length;

  function toggle(entryId) {
    setSelectedIds((current) => {
      const next = new Set(current);
      if (next.has(entryId)) {
        next.delete(entryId);
      } else {
        next.add(entryId);
      }
      return next;
    });
  }

  function toggleAll() {
    setSelectedIds((current) => {
      const next = new Set(current);
      for (const entry of visible) {
        if (allVisibleSelected) {
          next.delete(entry.id);
        } else {
          next.add(entry.id);
        }
      }
      return next;
    });
  }

  async function run(action, successMessage) {
    setBusy(true);
    setError(null);
    setSuccess(null);
    try {
      const result = await action();
      setSuccess(typeof successMessage === 'function' ? successMessage(result) : successMessage);
      return true;
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reach the server.');
      return false;
    } finally {
      setBusy(false);
      await reload();
    }
  }

  async function buy(ids) {
    const ok = await run(
      () => toBuyApi.buy(labId, ids),
      (result) =>
        `Bought ${result.unitCount} item${result.unitCount === 1 ? '' : 's'} for ${formatPrice(result.totalPrice)}. ` +
        'You can revert it from your notifications.',
    );
    if (ok) {
      onBought?.();
    }
  }

  async function remove(entry) {
    if (!window.confirm(`Take "${entry.name}" off the to-buy list without buying it?`)) {
      return;
    }
    const ok = await run(() => toBuyApi.remove(labId, entry.id), `"${entry.name}" was taken off the list.`);
    if (ok) {
      onRemoved?.();
    }
  }

  return (
    <section className="card to-buy" aria-labelledby="to-buy-title">
      <div className="card-head">
        <h2 id="to-buy-title">To buy</h2>
        <span className="muted">{entries ? entries.length : ''}</span>
      </div>

      <div className="to-buy-filters">
        <div className="form-field">
          <label htmlFor="to-buy-sector">Sector</label>
          <select
            id="to-buy-sector"
            className="select select-block"
            value={sectorFilter}
            onChange={(event) => setSectorFilter(event.target.value)}
          >
            <option value={ALL_SECTORS}>All sectors</option>
            {sectors.map((sector) => (
              <option key={sector.id} value={String(sector.id)}>
                {sector.name}
              </option>
            ))}
          </select>
        </div>

        <Autocomplete
          id="to-buy-search"
          label="Search"
          value={search}
          onChange={setSearch}
          suggestions={suggestions}
          placeholder="Item name..."
          emptyText="Nothing with that name in this list."
        />
      </div>

      <Alert>{error}</Alert>
      <Alert type="success">{success}</Alert>

      {!entries && <p className="muted">Loading...</p>}

      {entries && visible.length === 0 && (
        <p className="muted to-buy-empty">
          {entries.length === 0
            ? 'Nothing to buy. Use "Add item" and choose "Add to to-buy list".'
            : 'No entries match the filter.'}
        </p>
      )}

      {visible.length > 0 && (
        <>
          <label className="to-buy-select-all">
            <input type="checkbox" checked={allVisibleSelected} onChange={toggleAll} />
            Select all
          </label>

          <ul className="to-buy-list">
            {visible.map((entry) => (
              <li key={entry.id} className={`to-buy-row ${selectedIds.has(entry.id) ? 'selected' : ''}`}>
                <input
                  type="checkbox"
                  className="to-buy-check"
                  checked={selectedIds.has(entry.id)}
                  onChange={() => toggle(entry.id)}
                  aria-label={`Select ${entry.name}`}
                />
                <ItemImage src={entry.imageUrl} name={entry.name} className="item-image-xs" />
                <div className="to-buy-text">
                  <span className="to-buy-name">
                    {entry.name} <span className="muted">&times; {entry.quantity}</span>
                  </span>
                  <span className="muted small">
                    {sectorFilter === ALL_SECTORS && `${entry.sectorName} · `}
                    {entry.brand && `${entry.brand} · `}
                    {formatPrice(entry.totalPrice)}
                  </span>
                </div>
                <div className="to-buy-actions">
                  <button
                    type="button"
                    className="btn btn-primary btn-sm"
                    disabled={busy}
                    onClick={() => buy([entry.id])}
                  >
                    Buy
                  </button>
                  <button
                    type="button"
                    className="icon-only"
                    disabled={busy}
                    onClick={() => remove(entry)}
                    aria-label={`Remove ${entry.name} from the list`}
                    title="Remove from the list"
                  >
                    &times;
                  </button>
                </div>
              </li>
            ))}
          </ul>
        </>
      )}

      <div className="to-buy-foot">
        {selectedVisible.length > 0 && (
          <button
            type="button"
            className="btn btn-primary"
            disabled={busy}
            onClick={() => buy(selectedVisible.map((e) => e.id))}
          >
            Buy selected ({selectedVisible.length})
          </button>
        )}
        <div className="to-buy-total">
          <span className="muted small">
            {selectedVisible.length > 0 ? `Selected (${selectedVisible.length})` : `Total (${visible.length})`}
          </span>
          <strong>{formatPrice(total)}</strong>
        </div>
      </div>
    </section>
  );
}
