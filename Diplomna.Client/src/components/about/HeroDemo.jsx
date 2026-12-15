import { useEffect, useRef, useState } from 'react';

import { formatPrice } from '../../utils/format.js';
import { isUsable } from '../../utils/conditions.js';
import Icon from './Icon.jsx';

// A small, self-contained copy of a lab page: sectors, items and the to-buy list.
// Nothing here talks to the server — it is only there to show how the app feels.

const SECTORS = [
  { id: 'electronics', name: 'Electronics', icon: 'cpu' },
  { id: 'chemistry', name: 'Chemistry', icon: 'flask' },
  { id: 'tools', name: 'Tools', icon: 'wrench' },
];

const INITIAL_ITEMS = {
  electronics: [
    { name: 'Oscilloscope', brand: 'Rigol', pieces: ['New', 'Good', 'Bad'] },
    { name: 'Multimeter', brand: 'Fluke', pieces: ['Good', 'Good', 'Good', 'Broken'] },
    { name: 'Soldering station', brand: 'Hakko', pieces: ['New', 'Good'] },
  ],
  chemistry: [
    { name: 'Beaker 250 ml', brand: 'Pyrex', pieces: ['New', 'New', 'Good', 'Good', 'Good', 'Good', 'Broken'] },
    { name: 'Hot plate stirrer', brand: 'IKA', pieces: ['Good', 'Bad'] },
    { name: 'Micropipette', brand: 'Eppendorf', pieces: ['New', 'Good', 'Good'] },
  ],
  tools: [
    { name: 'Digital caliper', brand: 'Mitutoyo', pieces: ['Good', 'Good'] },
    { name: 'Cordless drill', brand: 'Bosch', pieces: ['Good', 'Unusable'] },
    { name: 'Torque wrench', brand: 'Wera', pieces: ['New'] },
  ],
};

const INITIAL_TO_BUY = [
  { id: 1, sector: 'electronics', name: 'Breadboard', brand: 'BusBoard', price: 8.5 },
  { id: 2, sector: 'electronics', name: 'Multimeter', brand: 'Fluke', price: 129 },
  { id: 3, sector: 'electronics', name: 'Jumper wires', brand: 'Adafruit', price: 4.95 },
  { id: 4, sector: 'chemistry', name: 'Nitrile gloves', brand: 'Ansell', price: 11.9 },
  { id: 5, sector: 'chemistry', name: 'Beaker 250 ml', brand: 'Pyrex', price: 6.4 },
  { id: 6, sector: 'tools', name: 'Drill bit set', brand: 'Bosch', price: 24.9 },
  { id: 7, sector: 'tools', name: 'Safety glasses', brand: '3M', price: 7.2 },
];

export default function HeroDemo() {
  const [sector, setSector] = useState('electronics');
  const [items, setItems] = useState(INITIAL_ITEMS);
  const [toBuy, setToBuy] = useState(INITIAL_TO_BUY);
  const [checked, setChecked] = useState(() => new Set());
  const [purchase, setPurchase] = useState(null); // { count, sectorName, before: { items, toBuy } }
  const [flash, setFlash] = useState(() => new Set());
  const timers = useRef([]);

  useEffect(() => () => timers.current.forEach(clearTimeout), []);

  const sectorToBuy = toBuy.filter((entry) => entry.sector === sector);
  const selected = sectorToBuy.filter((entry) => checked.has(entry.id));
  const total = selected.reduce((sum, entry) => sum + entry.price, 0);

  function toggle(id) {
    setChecked((prev) => {
      const next = new Set(prev);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
  }

  function buy(entries) {
    if (entries.length === 0) return;
    const before = { items, toBuy };
    const nextItems = { ...items, [sector]: [...items[sector]] };
    const added = new Set();

    for (const entry of entries) {
      const list = nextItems[sector];
      const index = list.findIndex((item) => item.name.toLowerCase() === entry.name.toLowerCase());
      if (index >= 0) {
        list[index] = { ...list[index], pieces: [...list[index].pieces, 'New'] };
      } else {
        list.push({ name: entry.name, brand: entry.brand, pieces: ['New'] });
      }
      added.add(`${sector}:${entry.name.toLowerCase()}`);
    }

    const ids = new Set(entries.map((entry) => entry.id));
    setItems(nextItems);
    setToBuy((prev) => prev.filter((entry) => !ids.has(entry.id)));
    setChecked((prev) => new Set([...prev].filter((id) => !ids.has(id))));
    setPurchase({ count: entries.length, sectorName: SECTORS.find((s) => s.id === sector).name, before });
    setFlash(added);

    timers.current.forEach(clearTimeout);
    timers.current = [
      setTimeout(() => setFlash(new Set()), 1600),
      setTimeout(() => setPurchase(null), 6000),
    ];
  }

  function revert() {
    if (!purchase) return;
    setItems(purchase.before.items);
    setToBuy(purchase.before.toBuy);
    setPurchase(null);
    setFlash(new Set());
  }

  function reset() {
    setItems(INITIAL_ITEMS);
    setToBuy(INITIAL_TO_BUY);
    setChecked(new Set());
    setPurchase(null);
  }

  const activeSector = SECTORS.find((s) => s.id === sector);

  return (
    <div className="demo-window hero-demo" aria-label="Interactive preview of a lab">
      <div className="demo-titlebar">
        <span className="demo-dots" aria-hidden="true">
          <i />
          <i />
          <i />
        </span>
        <span className="demo-titlebar-name">Physics Lab 2</span>
        <span className="demo-titlebar-tag">Inventory</span>
      </div>

      <div className="hero-demo-body">
        <div className="hero-demo-main">
          <div className="demo-tabs" role="tablist" aria-label="Sectors">
            {SECTORS.map((s) => (
              <button
                key={s.id}
                type="button"
                role="tab"
                aria-selected={s.id === sector}
                className={`demo-tab ${s.id === sector ? 'is-active' : ''}`}
                onClick={() => setSector(s.id)}
              >
                <Icon name={s.icon} size={14} />
                {s.name}
              </button>
            ))}
          </div>

          <ul className="demo-items" key={sector}>
            {items[sector].map((item) => {
              const usable = item.pieces.filter(isUsable).length;
              const isFlashing = flash.has(`${sector}:${item.name.toLowerCase()}`);
              return (
                <li key={item.name} className={`demo-item ${isFlashing ? 'is-new' : ''}`}>
                  <span className="demo-item-icon">
                    <Icon name={activeSector.icon} size={18} />
                  </span>
                  <span className="demo-item-text">
                    <strong>{item.name}</strong>
                    <span>{item.brand}</span>
                  </span>
                  <span className="demo-item-stock">
                    <span className="piece-bar" aria-hidden="true">
                      {item.pieces.map((condition, i) => (
                        <i key={i} className={`piece-${condition.toLowerCase()}`} />
                      ))}
                    </span>
                    <span className="demo-item-qty">{usable} usable</span>
                  </span>
                </li>
              );
            })}
          </ul>
        </div>

        <aside className="hero-demo-cart">
          <div className="hero-demo-cart-head">
            <Icon name="cart" size={16} />
            To buy
            <span className="demo-count">{sectorToBuy.length}</span>
          </div>

          {sectorToBuy.length === 0 ? (
            <p className="hero-demo-empty">
              All bought.{' '}
              <button type="button" className="link-button" onClick={reset}>
                Start over
              </button>
            </p>
          ) : (
            <ul className="hero-demo-cart-list">
              {sectorToBuy.map((entry) => (
                <li key={entry.id}>
                  <label className={checked.has(entry.id) ? 'is-checked' : ''}>
                    <input type="checkbox" checked={checked.has(entry.id)} onChange={() => toggle(entry.id)} />
                    <span className="hero-demo-cart-name">{entry.name}</span>
                    <span className="hero-demo-cart-price">{formatPrice(entry.price)}</span>
                  </label>
                </li>
              ))}
            </ul>
          )}

          <div className="hero-demo-cart-foot">
            <div className="hero-demo-total">
              <span>Selected</span>
              <strong>{formatPrice(total)}</strong>
            </div>
            <button
              type="button"
              className="btn btn-primary btn-sm btn-block"
              disabled={selected.length === 0}
              onClick={() => buy(selected)}
            >
              {selected.length > 1 ? `Buy ${selected.length} selected` : 'Buy selected'}
            </button>
          </div>
        </aside>
      </div>

      <div className={`demo-toast ${purchase ? 'is-visible' : ''}`} role="status">
        {purchase && (
          <>
            <Icon name="check" size={16} />
            <span>
              Bought {purchase.count} item{purchase.count === 1 ? '' : 's'} into {purchase.sectorName}
            </span>
            <button type="button" onClick={revert}>
              <Icon name="undo" size={14} />
              Revert
            </button>
          </>
        )}
      </div>
    </div>
  );
}
