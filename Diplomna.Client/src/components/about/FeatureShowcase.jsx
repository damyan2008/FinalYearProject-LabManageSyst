import { useEffect, useRef, useState } from 'react';

import { CONDITIONS, isUsable } from '../../utils/conditions.js';
import Icon from './Icon.jsx';

// Tabs on the About page, each with a small working demo. Nothing is sent to the server.

const TABS = [
  {
    id: 'conditions',
    icon: 'gauge',
    label: 'Piece conditions',
    title: 'Every piece has its own condition',
    text: 'Five multimeters are not always five working multimeters. Track each piece as New, Good, Bad, Broken or Unusable, and the count shows only what you can actually use.',
    points: ['Broken pieces stay on the list', 'Delete single pieces, not whole items'],
    Demo: ConditionsDemo,
  },
  {
    id: 'import',
    icon: 'upload',
    label: 'Spreadsheet import',
    title: 'Drop a spreadsheet, get a shopping list',
    text: 'Drag an order sheet onto a sector and its rows land in the to-buy list, pictures included. Rows with problems are skipped and reported by row number.',
    points: ['CSV, Excel and OpenDocument', 'Image links are downloaded for you'],
    Demo: ImportDemo,
  },
  {
    id: 'roles',
    icon: 'shield',
    label: 'Roles & access',
    title: 'The right people can do the right things',
    text: 'Owners, admins and members each see the actions they are allowed to take. Make a lab restricted and only owners and admins can delete anything.',
    points: ['Invite people by username', 'Nobody can change their own role'],
    Demo: RolesDemo,
  },
  {
    id: 'notifications',
    icon: 'bell',
    label: 'Notifications',
    title: 'Nothing happens behind your back',
    text: 'Invitations, purchases and reverts show up as notifications. Accept an invite or undo a purchase straight from the message.',
    points: ['Accept or decline invitations', 'One-click revert after buying'],
    Demo: NotificationsDemo,
  },
];

export default function FeatureShowcase() {
  const [active, setActive] = useState(TABS[0].id);
  const tab = TABS.find((t) => t.id === active);
  const { Demo } = tab;

  function handleKeyDown(event) {
    const index = TABS.findIndex((t) => t.id === active);
    let next = null;
    if (event.key === 'ArrowRight') next = (index + 1) % TABS.length;
    if (event.key === 'ArrowLeft') next = (index - 1 + TABS.length) % TABS.length;
    if (next === null) return;
    event.preventDefault();
    setActive(TABS[next].id);
    document.getElementById(`showcase-tab-${TABS[next].id}`)?.focus();
  }

  return (
    <div className="showcase">
      <div className="showcase-tabs" role="tablist" aria-label="Features" onKeyDown={handleKeyDown}>
        {TABS.map((t) => (
          <button
            key={t.id}
            id={`showcase-tab-${t.id}`}
            type="button"
            role="tab"
            aria-selected={t.id === active}
            aria-controls="showcase-panel"
            tabIndex={t.id === active ? 0 : -1}
            className={`showcase-tab ${t.id === active ? 'is-active' : ''}`}
            onClick={() => setActive(t.id)}
          >
            <Icon name={t.icon} size={18} />
            {t.label}
          </button>
        ))}
      </div>

      <div
        id="showcase-panel"
        className="showcase-panel"
        role="tabpanel"
        aria-labelledby={`showcase-tab-${active}`}
        key={active}
      >
        <div className="showcase-copy">
          <h3>{tab.title}</h3>
          <p className="muted">{tab.text}</p>
          <ul className="tick-list">
            {tab.points.map((point) => (
              <li key={point}>
                <Icon name="check" size={16} />
                {point}
              </li>
            ))}
          </ul>
        </div>
        <div className="showcase-demo">
          <Demo />
        </div>
      </div>
    </div>
  );
}

/* ---------- Piece conditions ---------- */

function ConditionsDemo() {
  const [pieces, setPieces] = useState(['New', 'Good', 'Good', 'Bad', 'Broken', 'Good']);
  const usable = pieces.filter(isUsable).length;

  function cycle(index) {
    setPieces((prev) =>
      prev.map((condition, i) =>
        i === index ? CONDITIONS[(CONDITIONS.indexOf(condition) + 1) % CONDITIONS.length] : condition,
      ),
    );
  }

  return (
    <div className="demo-window demo-pad">
      <div className="cond-head">
        <span className="demo-item-icon">
          <Icon name="cpu" size={18} />
        </span>
        <div>
          <strong>Oscilloscope</strong>
          <span className="muted"> · Rigol DS1054Z</span>
        </div>
        <div className="cond-count">
          <strong>{usable}</strong>
          <span>/ {pieces.length} usable</span>
        </div>
      </div>

      <div className="cond-meter" aria-hidden="true">
        <span style={{ width: `${(usable / pieces.length) * 100}%` }} />
      </div>

      <p className="demo-hint">Click a piece to change its condition</p>
      <div className="cond-pieces">
        {pieces.map((condition, i) => (
          <button
            key={i}
            type="button"
            className={`cond-piece piece-${condition.toLowerCase()} ${isUsable(condition) ? '' : 'is-out'}`}
            onClick={() => cycle(i)}
            aria-label={`Piece ${i + 1}: ${condition}. Click to change.`}
          >
            <span className="cond-piece-no">#{i + 1}</span>
            <span className="cond-piece-name" key={condition}>
              {condition}
            </span>
          </button>
        ))}
      </div>
    </div>
  );
}

/* ---------- Spreadsheet import ---------- */

const IMPORT_ROWS = [
  { kind: 'ok', text: 'Breadboard 830 · BusBoard · 8.50' },
  { kind: 'ok', text: 'Jumper wires (65) · Adafruit · 4.95' },
  { kind: 'warn', text: 'Row 4: image link could not be downloaded, added without a picture' },
  { kind: 'ok', text: 'USB-C cable · Anker · 9.99' },
  { kind: 'error', text: 'Row 6: Name is empty, not added' },
];

const FORMATS = ['CSV', 'TSV', 'XLSX', 'XLS', 'XLSB', 'XLSM', 'ODS', 'TXT'];

function ImportDemo() {
  const [state, setState] = useState('idle'); // idle | over | working | done
  const timer = useRef(null);

  useEffect(() => () => clearTimeout(timer.current), []);

  function start() {
    if (state === 'working') return;
    setState('working');
    clearTimeout(timer.current);
    timer.current = setTimeout(() => setState('done'), 1400);
  }

  function reset() {
    clearTimeout(timer.current);
    setState('idle');
  }

  const added = IMPORT_ROWS.filter((row) => row.kind !== 'error').length;

  return (
    <div className="demo-window demo-pad">
      {state !== 'done' ? (
        <>
          <div
            className={`drop-demo ${state === 'over' ? 'is-over' : ''} ${state === 'working' ? 'is-working' : ''}`}
            onDragOver={(event) => {
              event.preventDefault();
              if (state === 'idle') setState('over');
            }}
            onDragLeave={() => state === 'over' && setState('idle')}
            onDrop={(event) => {
              event.preventDefault();
              start();
            }}
          >
            {state === 'working' ? (
              <>
                <span className="drop-demo-spinner" aria-hidden="true" />
                <strong>Reading lab-order.xlsx…</strong>
                <span className="drop-demo-progress" aria-hidden="true">
                  <span />
                </span>
              </>
            ) : (
              <>
                <Icon name="upload" size={28} />
                <strong>Drop the file here</strong>
                <span className="muted">to add its rows to Electronics</span>
              </>
            )}
          </div>

          <div className="drop-demo-source">
            <button
              type="button"
              className="file-chip"
              draggable
              onDragStart={(event) => event.dataTransfer.setData('text/plain', 'lab-order.xlsx')}
              onClick={start}
              disabled={state === 'working'}
              title="Drag me onto the drop zone, or click"
            >
              <Icon name="file" size={18} />
              lab-order.xlsx
              <span className="file-chip-size">5 rows</span>
            </button>
            <span className="demo-hint">← drag it up, or just click</span>
          </div>
        </>
      ) : (
        <div className="import-demo-report">
          <div className="import-demo-head">
            <span className="import-demo-badge">
              <Icon name="check" size={16} />
            </span>
            <div>
              <strong>{added} items added to the to-buy list</strong>
              <span className="muted">lab-order.xlsx · Electronics</span>
            </div>
            <button type="button" className="link-button" onClick={reset}>
              Again
            </button>
          </div>
          <ul className="import-demo-rows">
            {IMPORT_ROWS.map((row, i) => (
              <li key={row.text} className={`row-${row.kind}`} style={{ animationDelay: `${i * 110}ms` }}>
                <Icon name={row.kind === 'error' ? 'x' : row.kind === 'warn' ? 'file' : 'check'} size={14} />
                {row.text}
              </li>
            ))}
          </ul>
        </div>
      )}

      <div className="format-pills" aria-label="Supported formats">
        {FORMATS.map((format) => (
          <span key={format}>{format}</span>
        ))}
      </div>
    </div>
  );
}

/* ---------- Roles ---------- */

const ROLES = ['Owner', 'Admin', 'Member'];

const PERMISSIONS = [
  { label: 'See the inventory and to-buy list', can: () => true },
  { label: 'Delete item pieces', can: (role, restricted) => !restricted || role !== 'Member' },
  { label: 'Add and remove sectors', can: (role) => role !== 'Member' },
  { label: 'Invite people to the lab', can: (role) => role !== 'Member' },
  { label: 'Change roles and remove members', can: (role) => role !== 'Member' },
  { label: 'Delete the lab', can: (role) => role === 'Owner' },
];

function RolesDemo() {
  const [role, setRole] = useState('Admin');
  const [restricted, setRestricted] = useState(true);

  return (
    <div className="demo-window demo-pad">
      <div className="roles-controls">
        <div className="segmented" role="radiogroup" aria-label="Role">
          {ROLES.map((r) => (
            <button
              key={r}
              type="button"
              role="radio"
              aria-checked={r === role}
              className={r === role ? 'is-active' : ''}
              onClick={() => setRole(r)}
            >
              {r}
            </button>
          ))}
        </div>

        <button
          type="button"
          role="switch"
          aria-checked={restricted}
          className={`switch ${restricted ? 'is-on' : ''}`}
          onClick={() => setRestricted((v) => !v)}
        >
          <span className="switch-track">
            <span className="switch-thumb" />
          </span>
          <Icon name="lock" size={14} />
          Restricted lab
        </button>
      </div>

      <ul className="perm-list">
        {PERMISSIONS.map((perm) => {
          const allowed = perm.can(role, restricted);
          return (
            <li key={perm.label} className={allowed ? 'is-allowed' : 'is-denied'}>
              <span className="perm-icon">
                <Icon name={allowed ? 'check' : 'x'} size={14} />
              </span>
              {perm.label}
            </li>
          );
        })}
      </ul>
    </div>
  );
}

/* ---------- Notifications ---------- */

const INITIAL_NOTES = [
  {
    id: 1,
    icon: 'users',
    text: (
      <>
        <strong>Maria</strong> invited you to <strong>Physics Lab 2</strong>
      </>
    ),
    actions: [
      { label: 'Accept', primary: true, result: 'You joined Physics Lab 2' },
      { label: 'Decline', result: 'Invitation declined' },
    ],
  },
  {
    id: 2,
    icon: 'cart',
    text: (
      <>
        You bought <strong>3 items</strong> into Chemistry
      </>
    ),
    actions: [{ label: 'Revert', icon: 'undo', result: 'Purchase reverted, items are back on the list' }],
  },
  {
    id: 3,
    icon: 'undo',
    text: (
      <>
        <strong>Ivan</strong> reverted a purchase in Tools
      </>
    ),
    actions: [],
  },
];

function NotificationsDemo() {
  const [results, setResults] = useState({});
  const unread = INITIAL_NOTES.filter((note) => note.actions.length > 0 && !results[note.id]).length;

  return (
    <div className="demo-window demo-pad">
      <div className="notes-head">
        <span className="notes-bell">
          <Icon name="bell" size={18} />
          {unread > 0 && <span className="notes-bell-count">{unread}</span>}
        </span>
        <strong>Notifications</strong>
        {Object.keys(results).length > 0 && (
          <button type="button" className="link-button" onClick={() => setResults({})}>
            Reset
          </button>
        )}
      </div>

      <ul className="notes-list">
        {INITIAL_NOTES.map((note) => {
          const result = results[note.id];
          return (
            <li key={note.id} className={`note ${result ? 'is-done' : ''}`}>
              <span className="note-icon">
                <Icon name={result ? 'check' : note.icon} size={16} />
              </span>
              <div className="note-body">
                <p>{result ?? note.text}</p>
                {!result && note.actions.length > 0 && (
                  <div className="note-actions">
                    {note.actions.map((action) => (
                      <button
                        key={action.label}
                        type="button"
                        className={`btn btn-sm ${action.primary ? 'btn-primary' : 'btn-secondary'}`}
                        onClick={() => setResults((prev) => ({ ...prev, [note.id]: action.result }))}
                      >
                        {action.icon && <Icon name={action.icon} size={14} />}
                        {action.label}
                      </button>
                    ))}
                  </div>
                )}
              </div>
            </li>
          );
        })}
      </ul>
    </div>
  );
}
