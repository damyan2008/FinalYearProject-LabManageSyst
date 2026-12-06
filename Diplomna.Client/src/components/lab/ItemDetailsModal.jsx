import { useCallback, useEffect, useState } from 'react';

import { ApiError } from '../../api/client.js';
import { itemsApi } from '../../api/inventoryApi.js';
import { CONDITIONS, isUsable } from '../../utils/conditions.js';
import { formatDate, formatPrice } from '../../utils/format.js';
import Alert from '../Alert.jsx';
import { ConditionBadge } from '../Badge.jsx';
import ItemImage from '../ItemImage.jsx';
import Modal from '../Modal.jsx';

/**
 * One item with every piece of it. Each piece has its own condition; Broken and Unusable pieces
 * stay in the list but no longer count towards the quantity.
 */
export default function ItemDetailsModal({ labId, itemId, canDelete, onClose, onChanged }) {
  const [item, setItem] = useState(null);
  const [error, setError] = useState(null);
  const [savingUnitId, setSavingUnitId] = useState(null);

  const reload = useCallback(async () => {
    try {
      setItem(await itemsApi.get(labId, itemId));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not load the item.');
    }
  }, [labId, itemId]);

  useEffect(() => {
    reload();
  }, [reload]);

  async function handleConditionChange(unit, condition) {
    setError(null);
    setSavingUnitId(unit.id);
    // Show the new value straight away.
    setItem((current) => ({
      ...current,
      units: current.units.map((u) => (u.id === unit.id ? { ...u, condition } : u)),
    }));
    try {
      await itemsApi.changeUnitCondition(labId, itemId, unit.id, condition);
      onChanged?.();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reach the server.');
    } finally {
      setSavingUnitId(null);
      await reload();
    }
  }

  async function handleDelete(unit) {
    const isLast = item.units.length === 1;
    const question = isLast
      ? `Delete the last piece of "${item.name}"? The item will be removed from the sector.`
      : `Delete piece #${unit.number} of "${item.name}"?`;
    if (!window.confirm(question)) {
      return;
    }

    setError(null);
    setSavingUnitId(unit.id);
    try {
      const { itemRemoved } = await itemsApi.deleteUnit(labId, itemId, unit.id);
      onChanged?.();
      if (itemRemoved) {
        onClose();
        return;
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reach the server.');
    }
    setSavingUnitId(null);
    await reload();
  }

  return (
    <Modal title={item?.name ?? 'Item'} onClose={onClose} labelledBy="item-details-title" size="lg">
      <div className="modal-wide-content">
        <Alert>{error}</Alert>

        {!item && !error && <p className="muted">Loading...</p>}

        {item && (
          <>
            <div className="item-details-head">
              <ItemImage src={item.imageUrl} name={item.name} className="item-image-lg" />
              <div className="item-details-info">
                {item.description && <p className="item-details-description">{item.description}</p>}
                <dl className="details details-compact">
                  <dt>Sector</dt>
                  <dd>{item.sectorName}</dd>
                  <dt>Quantity</dt>
                  <dd>
                    <strong>{item.quantity}</strong> usable
                    {item.totalUnits !== item.quantity && <span className="muted"> of {item.totalUnits}</span>}
                  </dd>
                  <dt>Price</dt>
                  <dd>{formatPrice(item.price)} per piece</dd>
                  <dt>Added</dt>
                  <dd>{formatDate(item.createdOn)}</dd>
                </dl>
              </div>
            </div>

            <h3 className="units-title">Pieces</h3>
            <ul className="unit-list">
              {item.units.map((unit) => (
                <li key={unit.id} className={`unit-row ${isUsable(unit.condition) ? '' : 'unit-row-out'}`}>
                  <span className="unit-number">#{unit.number}</span>
                  <span className="muted small unit-date">Added {formatDate(unit.createdOn)}</span>
                  {!isUsable(unit.condition) && <span className="muted small">not counted</span>}
                  <span className="unit-condition">
                    <ConditionBadge condition={unit.condition} />
                    <select
                      className="select"
                      value={unit.condition}
                      disabled={savingUnitId === unit.id}
                      onChange={(event) => handleConditionChange(unit, event.target.value)}
                      aria-label={`Condition of piece ${unit.number}`}
                    >
                      {CONDITIONS.map((condition) => (
                        <option key={condition} value={condition}>
                          {condition}
                        </option>
                      ))}
                    </select>
                    {canDelete && (
                      <button
                        type="button"
                        className="btn btn-danger-ghost btn-sm"
                        disabled={savingUnitId === unit.id}
                        onClick={() => handleDelete(unit)}
                        aria-label={`Delete piece ${unit.number}`}
                      >
                        Delete
                      </button>
                    )}
                  </span>
                </li>
              ))}
            </ul>
          </>
        )}
      </div>
    </Modal>
  );
}
