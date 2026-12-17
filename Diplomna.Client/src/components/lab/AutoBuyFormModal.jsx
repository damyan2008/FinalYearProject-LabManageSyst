import { useEffect, useMemo, useRef, useState } from 'react';

import { ApiError } from '../../api/client.js';
import { autoBuyApi } from '../../api/inventoryApi.js';
import { browserTimeZone, FREQUENCIES, WEEKDAYS } from '../../utils/autobuy.js';
import { formatPrice } from '../../utils/format.js';
import Alert from '../Alert.jsx';
import { ConditionBadge } from '../Badge.jsx';
import FormField from '../FormField.jsx';
import ItemImage from '../ItemImage.jsx';
import Modal from '../Modal.jsx';

const DAYS_OF_MONTH = Array.from({ length: 31 }, (_, i) => i + 1);

/**
 * "Add autobuy" for one sector. Ticking an item ticks all its pieces; single pieces can then be unticked.
 * When it runs, only the ticked pieces that are not New are replaced.
 */
export default function AutoBuyFormModal({ labId, sector, canManage, onClose, onCreated }) {
  const [items, setItems] = useState(null);
  const [loadError, setLoadError] = useState(null);
  // itemId -> Set of unticked unit ids, for every ticked item.
  const [selection, setSelection] = useState(() => new Map());
  const [expanded, setExpanded] = useState(() => new Set());
  const [values, setValues] = useState({
    name: '',
    frequency: 'Weekly',
    dayOfWeek: 'Monday',
    dayOfMonth: '1',
    time: '09:00',
  });
  const [errors, setErrors] = useState({});
  const [message, setMessage] = useState(null);
  const [submitting, setSubmitting] = useState(false);
  const timeZone = browserTimeZone();

  useEffect(() => {
    let cancelled = false;
    autoBuyApi
      .getItemOptions(labId, sector.id)
      .then((list) => !cancelled && setItems(list))
      .catch((err) => {
        if (!cancelled) {
          setLoadError(err instanceof ApiError ? err.message : 'Could not load the items.');
          setItems([]);
        }
      });
    return () => {
      cancelled = true;
    };
  }, [labId, sector.id]);

  function set(field) {
    return (event) => setValues((current) => ({ ...current, [field]: event.target.value }));
  }

  function toggleItem(item) {
    setSelection((current) => {
      const next = new Map(current);
      if (next.has(item.id)) {
        next.delete(item.id);
      } else {
        next.set(item.id, new Set());
      }
      return next;
    });
  }

  function toggleUnit(item, unitId) {
    setSelection((current) => {
      const next = new Map(current);
      const excluded = new Set(next.get(item.id) ?? []);
      if (excluded.has(unitId)) {
        excluded.delete(unitId);
      } else {
        excluded.add(unitId);
      }
      // Every piece unticked = the item isn't selected any more.
      if (item.units.length > 0 && excluded.size === item.units.length) {
        next.delete(item.id);
      } else {
        next.set(item.id, excluded);
      }
      return next;
    });
  }

  function toggleExpanded(itemId) {
    setExpanded((current) => {
      const next = new Set(current);
      if (next.has(itemId)) {
        next.delete(itemId);
      } else {
        next.add(itemId);
      }
      return next;
    });
  }

  const allSelected = items !== null && items.length > 0 && items.every((i) => selection.has(i.id));

  function toggleAll() {
    setSelection(allSelected ? new Map() : new Map((items ?? []).map((i) => [i.id, new Set()])));
  }

  // What would be replaced if it ran right now: ticked pieces that are not New.
  const preview = useMemo(() => {
    let pieces = 0;
    let cost = 0;
    for (const item of items ?? []) {
      const excluded = selection.get(item.id);
      if (!excluded) continue;
      const due = item.units.filter((u) => u.condition !== 'New' && !excluded.has(u.id)).length;
      pieces += due;
      cost += due * item.price;
    }
    return { pieces, cost };
  }, [items, selection]);

  async function submit(event) {
    event.preventDefault();
    setMessage(null);

    const found = {};
    if (selection.size === 0) found.items = ['Select at least one item.'];
    if (!/^([01]\d|2[0-3]):[0-5]\d$/.test(values.time)) found.time = ['Choose a time.'];
    setErrors(found);
    if (Object.keys(found).length > 0) {
      return;
    }

    setSubmitting(true);
    try {
      const created = await autoBuyApi.create(labId, {
        sectorId: sector.id,
        name: values.name.trim() || null,
        frequency: values.frequency,
        dayOfWeek: values.frequency === 'Weekly' ? values.dayOfWeek : null,
        dayOfMonth: values.frequency === 'Monthly' ? Number(values.dayOfMonth) : null,
        time: values.time,
        timeZone,
        items: [...selection.entries()].map(([itemId, excluded]) => ({
          itemId,
          excludedUnitIds: [...excluded],
        })),
      });
      onCreated(created);
    } catch (err) {
      if (err instanceof ApiError) {
        setErrors(err.fieldErrors);
        setMessage(err.message);
      } else {
        setMessage('Could not reach the server.');
      }
      setSubmitting(false);
    }
  }

  return (
    <Modal title={`Add autobuy: ${sector.name}`} onClose={onClose} labelledBy="autobuy-form-title" size="lg">
      <form className="modal-form" noValidate onSubmit={submit}>
        <Alert messages={errors['']}>{message}</Alert>

        <FormField
          label="Name (optional)"
          name="autobuy-name"
          value={values.name}
          onChange={set('name')}
          errors={errors.name}
          maxLength={100}
          placeholder="e.g. Monthly glassware refresh"
        />

        <fieldset className="autobuy-fieldset">
          <legend>When</legend>

          <div className="segmented" role="radiogroup" aria-label="How often">
            {Object.entries(FREQUENCIES).map(([value, label]) => (
              <label key={value} className={`segmented-option ${values.frequency === value ? 'active' : ''}`}>
                <input
                  type="radio"
                  name="autobuy-frequency"
                  value={value}
                  checked={values.frequency === value}
                  onChange={set('frequency')}
                />
                {label}
              </label>
            ))}
          </div>

          <div className="form-row">
            {values.frequency === 'Weekly' ? (
              <div className="form-field">
                <label htmlFor="autobuy-weekday">Day</label>
                <select id="autobuy-weekday" className="select select-block" value={values.dayOfWeek}
                  onChange={set('dayOfWeek')}>
                  {WEEKDAYS.map((day) => (
                    <option key={day} value={day}>
                      {day}
                    </option>
                  ))}
                </select>
                {errors.dayOfWeek?.map((m) => <span key={m} className="field-error">{m}</span>)}
              </div>
            ) : (
              <div className="form-field">
                <label htmlFor="autobuy-monthday">Day of the month</label>
                <select id="autobuy-monthday" className="select select-block" value={values.dayOfMonth}
                  onChange={set('dayOfMonth')}>
                  {DAYS_OF_MONTH.map((day) => (
                    <option key={day} value={day}>
                      {day}
                    </option>
                  ))}
                </select>
                {Number(values.dayOfMonth) > 28 && (
                  <span className="field-hint">In shorter months it runs on the last day.</span>
                )}
                {errors.dayOfMonth?.map((m) => <span key={m} className="field-error">{m}</span>)}
              </div>
            )}

            <FormField label="Time" name="autobuy-time" type="time" value={values.time} onChange={set('time')}
              errors={errors.time ?? errors.timeZone} hint={`Your time (${timeZone}).`} required />
          </div>
        </fieldset>

        <fieldset className="autobuy-fieldset">
          <legend>Items</legend>
          <p className="field-hint">
            Ticking an item ticks all its pieces, also ones added later. Open &quot;Pieces&quot; to untick some.
            When it runs, only ticked pieces that are <strong>not New</strong> are replaced with new ones.
          </p>

          <Alert>{loadError}</Alert>
          {!items && <p className="muted">Loading items...</p>}
          {items && items.length === 0 && !loadError && (
            <p className="muted">This sector has no items yet.</p>
          )}

          {items && items.length > 0 && (
            <>
              <label className="to-buy-select-all">
                <input type="checkbox" checked={allSelected} onChange={toggleAll} />
                Select all
              </label>
              <ul className="autobuy-pick-list" aria-invalid={errors.items ? true : undefined}>
                {items.map((item) => (
                  <PickRow
                    key={item.id}
                    item={item}
                    excluded={selection.get(item.id)}
                    isExpanded={expanded.has(item.id)}
                    onToggleItem={() => toggleItem(item)}
                    onToggleUnit={(unitId) => toggleUnit(item, unitId)}
                    onToggleExpanded={() => toggleExpanded(item.id)}
                  />
                ))}
              </ul>
            </>
          )}
          {errors.items?.map((m) => <span key={m} className="field-error">{m}</span>)}
        </fieldset>

        <p className="muted small autobuy-preview">
          {preview.pieces > 0
            ? `If it ran now: ${preview.pieces} worn piece${preview.pieces === 1 ? '' : 's'} replaced, about ${formatPrice(preview.cost)}.`
            : 'If it ran now, nothing would be replaced: every ticked piece is New.'}
          {!canManage && ' An owner or admin has to approve it before it starts.'}
        </p>

        <div className="modal-actions">
          <button type="button" className="btn btn-secondary" onClick={onClose} disabled={submitting}>
            Cancel
          </button>
          <button type="submit" className="btn btn-primary" disabled={submitting || !items}>
            {submitting ? 'Saving...' : canManage ? 'Add autobuy' : 'Send request'}
          </button>
        </div>
      </form>
    </Modal>
  );
}

function PickRow({ item, excluded, isExpanded, onToggleItem, onToggleUnit, onToggleExpanded }) {
  const checkboxRef = useRef(null);
  const isSelected = excluded !== undefined;
  const isPartial = isSelected && excluded.size > 0;
  const worn = item.units.filter((u) => u.condition !== 'New').length;

  // "Some pieces unticked" shows as the dash state of the item's checkbox.
  useEffect(() => {
    if (checkboxRef.current) {
      checkboxRef.current.indeterminate = isPartial;
    }
  }, [isPartial]);

  return (
    <li className={`autobuy-pick ${isSelected ? 'selected' : ''}`}>
      <div className="autobuy-pick-head">
        <input
          ref={checkboxRef}
          type="checkbox"
          className="to-buy-check"
          checked={isSelected}
          onChange={onToggleItem}
          aria-label={`Select ${item.name}`}
        />
        <ItemImage src={item.imageUrl} name={item.name} className="item-image-xs" />
        <div className="to-buy-text">
          <span className="to-buy-name">{item.name}</span>
          <span className="muted small">
            {item.units.length} piece{item.units.length === 1 ? '' : 's'} · {worn} not New
            {isPartial && ` · ${excluded.size} unticked`}
          </span>
        </div>
        {isSelected && item.units.length > 0 && (
          <button type="button" className="btn btn-secondary btn-sm" onClick={onToggleExpanded}
            aria-expanded={isExpanded}>
            Pieces {isExpanded ? '▴' : '▾'}
          </button>
        )}
      </div>

      {isSelected && isExpanded && (
        <ul className="autobuy-units">
          {item.units.map((unit) => (
            <li key={unit.id}>
              <label className="autobuy-unit">
                <input
                  type="checkbox"
                  className="to-buy-check"
                  checked={!excluded.has(unit.id)}
                  onChange={() => onToggleUnit(unit.id)}
                />
                <span>#{unit.number}</span>
                <ConditionBadge condition={unit.condition} />
                {unit.condition === 'New' && <span className="muted small">not replaced while New</span>}
              </label>
            </li>
          ))}
        </ul>
      )}
    </li>
  );
}
