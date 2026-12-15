import { useCallback, useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';

import { ApiError } from '../../api/client.js';
import { sectorsApi, toBuyApi } from '../../api/inventoryApi.js';
import Alert from '../../components/Alert.jsx';
import { ConditionBadge } from '../../components/Badge.jsx';
import ItemImage from '../../components/ItemImage.jsx';
import AddItemModal from '../../components/lab/AddItemModal.jsx';
import ImportReport from '../../components/lab/ImportReport.jsx';
import ItemDetailsModal from '../../components/lab/ItemDetailsModal.jsx';
import SectorFormModal from '../../components/lab/SectorFormModal.jsx';
import SpreadsheetDropZone, {
  SPREADSHEET_COLUMNS,
  SPREADSHEET_EXTENSIONS,
} from '../../components/lab/SpreadsheetDropZone.jsx';
import { useLab } from '../../hooks/useLab.js';

const SPREADSHEET_MAX_MB = 5;

/** Why the server refused the whole file, in words for the import report. */
function importFailureMessage(err) {
  if (!(err instanceof ApiError)) {
    return 'Could not reach the server.';
  }
  if (err.status >= 500) {
    return 'The server could not save the items. Try again; if it keeps happening, check the API terminal.';
  }
  if (err.status === 413) {
    return `The file is too large (max ${SPREADSHEET_MAX_MB} MB).`;
  }
  return err.fieldErrors.file?.[0] ?? err.fieldErrors.sectorId?.[0] ?? err.message;
}

/** Sector tabs on top, the selected sector's items as cards underneath. */
export default function LabInventoryPage() {
  const { labId, lab, sectors, reloadSectors, itemsVersion, itemsChanged, toBuyChanged } = useLab();
  const [searchParams, setSearchParams] = useSearchParams();
  const [items, setItems] = useState(null);
  const [error, setError] = useState(null);
  const [success, setSuccess] = useState(null);
  const [dialog, setDialog] = useState(null); // 'sector' | 'item' | { itemId }
  const [importingFile, setImportingFile] = useState(null); // name of the spreadsheet being imported
  const [importReport, setImportReport] = useState(null); // { fileName, result } or { fileName, failure }
  const fileInputRef = useRef(null);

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
    setImportReport(null);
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
    setImportReport(null);
    if (target === 'toBuy') {
      toBuyChanged();
    } else {
      itemsChanged();
    }
  }

  // A spreadsheet dropped anywhere on the page (or picked with "Import file") goes to this sector's to-buy list.
  async function importSpreadsheet(files) {
    setError(null);
    setSuccess(null);
    setImportReport(null);

    if (files.length > 1) {
      setImportReport({
        fileName: `${files.length} files`,
        failure: 'Drop one file at a time.',
      });
      return;
    }

    const file = files[0];
    const dot = file.name.lastIndexOf('.');
    const extension = dot >= 0 ? file.name.slice(dot).toLowerCase() : '';

    if (!SPREADSHEET_EXTENSIONS.includes(extension)) {
      setImportReport({
        fileName: file.name,
        failure: 'This is not a spreadsheet. Use a .csv, .xlsx, .xls or .ods file.',
      });
      return;
    }
    if (file.size > SPREADSHEET_MAX_MB * 1024 * 1024) {
      setImportReport({ fileName: file.name, failure: `The file is too large (max ${SPREADSHEET_MAX_MB} MB).` });
      return;
    }

    setImportingFile(file.name);
    try {
      const result = await toBuyApi.importFile(labId, sectorId, file);
      setImportReport({ fileName: file.name, result });
      if (result.addedCount > 0) {
        toBuyChanged();
      }
    } catch (err) {
      setImportReport({ fileName: file.name, failure: importFailureMessage(err) });
    } finally {
      setImportingFile(null);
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
            <input
              ref={fileInputRef}
              type="file"
              accept={SPREADSHEET_EXTENSIONS.join(',')}
              className="visually-hidden"
              tabIndex={-1}
              aria-hidden="true"
              onChange={(event) => {
                const files = [...event.target.files];
                event.target.value = ''; // so picking the same file again still fires onChange
                if (files.length > 0) importSpreadsheet(files);
              }}
            />
            <button
              type="button"
              className="btn btn-secondary"
              disabled={importingFile !== null}
              onClick={() => fileInputRef.current?.click()}
              title={`Add a spreadsheet (${SPREADSHEET_COLUMNS}) to this sector's to-buy list. You can also drop it anywhere on the page.`}
            >
              Import file
            </button>
            <button type="button" className="btn btn-primary" onClick={() => setDialog('item')}>
              + Add item
            </button>
          </div>
        </div>

        <Alert>{error}</Alert>
        <Alert type="success">{success}</Alert>
        {importReport && <ImportReport report={importReport} onClose={() => setImportReport(null)} />}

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

      <SpreadsheetDropZone
        sectorName={sector.name}
        disabled={dialog !== null || importingFile !== null}
        busyText={importingFile && `Adding items from "${importingFile}"...`}
        onFiles={importSpreadsheet}
      />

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
