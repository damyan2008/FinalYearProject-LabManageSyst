import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';

import { ApiError } from '../../api/client.js';
import { sectorsApi } from '../../api/inventoryApi.js';
import Alert from '../../components/Alert.jsx';
import { ConditionBadge } from '../../components/Badge.jsx';
import ItemImage from '../../components/ItemImage.jsx';
import AddItemModal from '../../components/lab/AddItemModal.jsx';
import ItemDetailsModal from '../../components/lab/ItemDetailsModal.jsx';
import SectorFormModal from '../../components/lab/SectorFormModal.jsx';
import { useLab } from '../../hooks/useLab.js';

/** Sector tabs on top, the selected sector's items as cards underneath. */
export default function LabInventoryPage() {
  const { labId, lab, sectors, reloadSectors, itemsVersion, itemsChanged, toBuyChanged } = useLab();
  const [searchParams, setSearchParams] = useSearchParams();
  const [items, setItems] = useState(null);
  const [error, setError] = useState(null);
  const [success, setSuccess] = useState(null);
  const [dialog, setDialog] = useState(null); // 'sector' | 'item' | { itemId }

  // The selected sector lives in the URL (?sector=3) so it survives a refresh.
  const requestedId = Number(searchParams.get('sector'));
  const sector = sectors.find((s) => s.id === requestedId) ?? sectors[0] ?? null;
  const sectorId = sector?.id ?? null;

  function selectSector(id) {
    setSearchParams(id ? { sector: String(id) } : {}, { replace: true });
  }

  const loadItems = useCallback(async () => {
    if (!sectorId) {
      setItems([]);
      return;
    }
    try {
      setItems(await sectorsApi.getItems(labId, sectorId));
      setError(null);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not load the items.');
      setItems([]);
    }
  }, [labId, sectorId]);

  useEffect(() => {
    setItems(null);
  }, [sectorId]);

  useEffect(() => {
    loadItems();
  }, [loadItems, itemsVersion]);

  async function handleRemoveSector() {
    const parts = [];
    if (sector.itemCount > 0) parts.push(`${sector.itemCount} item${sector.itemCount === 1 ? '' : 's'}`);
    if (sector.toBuyCount > 0) parts.push(`${sector.toBuyCount} to-buy entr${sector.toBuyCount === 1 ? 'y' : 'ies'}`);
    const warning = parts.length > 0 ? `\n\nIts ${parts.join(' and ')} will be hidden too.` : '';

    if (!window.confirm(`Remove the sector "${sector.name}"?${warning}`)) {
      return;
    }

    setError(null);
    setSuccess(null);
    try {
      await sectorsApi.remove(labId, sector.id);
      setSuccess(`Sector "${sector.name}" was removed.`);
      selectSector(null);
      // Its to-buy entries are hidden as well.
      toBuyChanged();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reach the server.');
      reloadSectors();
    }
  }

  function handleAdded(target, message) {
    setDialog(null);
    setSuccess(message);
    setError(null);
    if (target === 'toBuy') {
      toBuyChanged();
    } else {
      itemsChanged();
    }
  }

  if (sectors.length === 0) {
    return (
      <>
        <div className="card empty-state">
          <h2>No sectors yet</h2>
          <p className="muted">
            Sectors split the lab's items into groups, e.g. &quot;Chemicals&quot; or &quot;Electronics&quot;.
            {!lab.canManageSectors && ' Ask an owner or admin to create the first one.'}
          </p>
          {lab.canManageSectors && (
            <button type="button" className="btn btn-primary" onClick={() => setDialog('sector')}>
              Create the first sector
            </button>
          )}
        </div>
        {dialog === 'sector' && (
          <SectorFormModal
            labId={labId}
            onClose={() => setDialog(null)}
            onCreated={(created) => {
              setDialog(null);
              reloadSectors();
              selectSector(created.id);
            }}
          />
        )}
      </>
    );
  }

  return (
    <>
      <div className="sector-bar" role="tablist" aria-label="Sectors">
        {sectors.map((s) => (
          <button
            key={s.id}
            type="button"
            role="tab"
            aria-selected={s.id === sectorId}
            className={`sector-pill ${s.id === sectorId ? 'active' : ''}`}
            onClick={() => selectSector(s.id)}
          >
            {s.name}
            <span className="sector-pill-count">{s.itemCount}</span>
          </button>
        ))}
        {lab.canManageSectors && (
          <button type="button" className="sector-pill sector-pill-add" onClick={() => setDialog('sector')}>
            + Add sector
          </button>
        )}
      </div>

      <section className="card sector-panel" role="tabpanel">
        <div className="sector-head">
          <div className="sector-head-text">
            <h2>{sector.name}</h2>
            {sector.description && <p className="muted">{sector.description}</p>}
          </div>
          <div className="sector-head-actions">
            {lab.canManageSectors && (
              <button type="button" className="btn btn-danger-ghost btn-sm" onClick={handleRemoveSector}>
                Remove sector
              </button>
            )}
            <button type="button" className="btn btn-primary" onClick={() => setDialog('item')}>
              + Add item
            </button>
          </div>
        </div>

        <Alert>{error}</Alert>
        <Alert type="success">{success}</Alert>

        {!items && <p className="muted">Loading items...</p>}

        {items && items.length === 0 && (
          <p className="muted empty-inline">No items in this sector yet. Use &quot;Add item&quot; to add some.</p>
        )}

        {items && items.length > 0 && (
          <ul className="item-grid">
            {items.map((item) => (
              <li key={item.id}>
                <button type="button" className="item-card" onClick={() => setDialog({ itemId: item.id })}>
                  <ItemImage src={item.imageUrl} name={item.name} className="item-card-image" />
                  <span className="item-card-body">
                    <span className="item-card-head">
                      <span className="item-card-name">{item.name}</span>
                      <span className={`item-card-qty ${item.quantity === 0 ? 'zero' : ''}`} title="Usable pieces">
                        &times;{item.quantity}
                      </span>
                    </span>
                    {item.description && <span className="item-card-description">{item.description}</span>}
                    <span className="item-card-conditions">
                      {item.conditions.map((c) => (
                        <ConditionBadge
                          key={c.condition}
                          condition={c.condition}
                          count={item.totalUnits > 1 ? c.count : undefined}
                        />
                      ))}
                    </span>
                  </span>
                </button>
              </li>
            ))}
          </ul>
        )}
      </section>

      {dialog === 'sector' && (
        <SectorFormModal
          labId={labId}
          onClose={() => setDialog(null)}
          onCreated={(created) => {
            setDialog(null);
            setSuccess(`Sector "${created.name}" was created.`);
            reloadSectors();
            selectSector(created.id);
          }}
        />
      )}

      {dialog === 'item' && (
        <AddItemModal
          labId={labId}
          sectors={sectors}
          defaultSectorId={sectorId}
          onClose={() => setDialog(null)}
          onAdded={handleAdded}
        />
      )}

      {dialog?.itemId && (
        <ItemDetailsModal
          labId={labId}
          itemId={dialog.itemId}
          canDelete={lab.canDeleteItems}
          onClose={() => setDialog(null)}
          onChanged={itemsChanged}
        />
      )}
    </>
  );
}
