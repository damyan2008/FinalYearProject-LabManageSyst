import { useEffect, useMemo, useState } from 'react';

import { ApiError } from '../../api/client.js';
import { autoBuyApi } from '../../api/inventoryApi.js';
import { formatTime, sectorColour, WEEKDAYS } from '../../utils/autobuy.js';
import Alert from '../Alert.jsx';
import Badge from '../Badge.jsx';
import Modal from '../Modal.jsx';

const ALL_SECTORS = 'all';
const GRID_DAYS = 42; // 6 weeks, Monday first
const RUNS_PER_CELL = 2;

function dayKey(date) {
  return `${date.getFullYear()}-${date.getMonth()}-${date.getDate()}`;
}

function sameDay(a, b) {
  return dayKey(a) === dayKey(b);
}

/**
 * Month view of every planned autobuy of the lab, all sectors. Everyone in the lab can see it;
 * nothing can be changed here. Click a day to see its runs.
 */
export default function AutoBuyCalendarModal({ labId, sectors, onClose }) {
  const today = new Date();
  const [month, setMonth] = useState(() => new Date(today.getFullYear(), today.getMonth(), 1));
  const [sectorFilter, setSectorFilter] = useState(ALL_SECTORS);
  const [selectedDay, setSelectedDay] = useState(() => today);
  const [runs, setRuns] = useState(null);
  const [error, setError] = useState(null);

  // The 6-week grid around the month, starting on a Monday.
  const days = useMemo(() => {
    const offset = (month.getDay() + 6) % 7;
    return Array.from(
      { length: GRID_DAYS },
      (_, i) => new Date(month.getFullYear(), month.getMonth(), 1 - offset + i),
    );
  }, [month]);

  useEffect(() => {
    let cancelled = false;
    const from = days[0];
    const to = new Date(days[GRID_DAYS - 1].getFullYear(), days[GRID_DAYS - 1].getMonth(), days[GRID_DAYS - 1].getDate() + 1);

    setRuns(null);
    autoBuyApi
      .getCalendar(labId, from, to)
      .then((list) => {
        if (!cancelled) {
          setRuns(list);
          setError(null);
        }
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.message : 'Could not load the calendar.');
          setRuns([]);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [labId, days]);

  const byDay = useMemo(() => {
    const map = new Map();
    for (const run of runs ?? []) {
      if (sectorFilter !== ALL_SECTORS && String(run.sectorId) !== sectorFilter) continue;
      const key = dayKey(new Date(run.runsOn));
      map.set(key, [...(map.get(key) ?? []), run]);
    }
    return map;
  }, [runs, sectorFilter]);

  function moveMonth(delta) {
    setMonth((current) => new Date(current.getFullYear(), current.getMonth() + delta, 1));
  }

  function goToToday() {
    setMonth(new Date(today.getFullYear(), today.getMonth(), 1));
    setSelectedDay(today);
  }

  const selectedRuns = selectedDay ? byDay.get(dayKey(selectedDay)) ?? [] : [];
  const monthTitle = month.toLocaleDateString(undefined, { month: 'long', year: 'numeric' });
  const usedSectorIds = new Set((runs ?? []).map((r) => r.sectorId));

  return (
    <Modal title="Autobuy calendar" onClose={onClose} labelledBy="autobuy-calendar-title" size="xl">
      <div className="calendar-toolbar">
        <div className="calendar-nav">
          <button type="button" className="btn btn-secondary btn-sm" onClick={() => moveMonth(-1)}
            aria-label="Previous month">
            &lsaquo;
          </button>
          <strong className="calendar-month" aria-live="polite">{monthTitle}</strong>
          <button type="button" className="btn btn-secondary btn-sm" onClick={() => moveMonth(1)}
            aria-label="Next month">
            &rsaquo;
          </button>
          <button type="button" className="btn btn-secondary btn-sm" onClick={goToToday}>
            Today
          </button>
        </div>
        <select
          className="select"
          value={sectorFilter}
          onChange={(event) => setSectorFilter(event.target.value)}
          aria-label="Sector"
        >
          <option value={ALL_SECTORS}>All sectors</option>
          {sectors.map((s) => (
            <option key={s.id} value={String(s.id)}>
              {s.name}
            </option>
          ))}
        </select>
      </div>

      <Alert>{error}</Alert>

      <div className={`calendar ${runs === null ? 'loading' : ''}`} role="grid" aria-label={monthTitle}>
        <div className="calendar-row calendar-weekdays" role="row">
          {WEEKDAYS.map((day) => (
            <span key={day} role="columnheader" className="calendar-weekday">
              {day.slice(0, 3)}
            </span>
          ))}
        </div>
        {Array.from({ length: GRID_DAYS / 7 }, (_, week) => (
          <div key={week} className="calendar-row" role="row">
            {days.slice(week * 7, week * 7 + 7).map((day) => {
              const dayRuns = byDay.get(dayKey(day)) ?? [];
              const classes = [
                'calendar-day',
                day.getMonth() !== month.getMonth() && 'outside',
                sameDay(day, today) && 'today',
                selectedDay && sameDay(day, selectedDay) && 'selected',
                day < new Date(today.getFullYear(), today.getMonth(), today.getDate()) && 'past',
              ].filter(Boolean).join(' ');

              return (
                <button
                  key={dayKey(day)}
                  type="button"
                  role="gridcell"
                  className={classes}
                  aria-selected={selectedDay ? sameDay(day, selectedDay) : false}
                  aria-label={`${day.toLocaleDateString(undefined, { weekday: 'long', day: 'numeric', month: 'long' })}: ${
                    dayRuns.length === 0 ? 'no autobuy' : `${dayRuns.length} autobuy${dayRuns.length === 1 ? '' : 's'}`
                  }`}
                  onClick={() => setSelectedDay(day)}
                >
                  <span className="calendar-date">{day.getDate()}</span>
                  {dayRuns.slice(0, RUNS_PER_CELL).map((run) => (
                    <span
                      key={`${run.settingId}-${run.runsOn}`}
                      className={`calendar-run ${run.status === 'Pending' ? 'pending' : ''}`}
                      style={{ '--run-colour': sectorColour(sectors, run.sectorId) }}
                    >
                      {formatTime(run.runsOn)} {run.displayName}
                    </span>
                  ))}
                  {dayRuns.length > RUNS_PER_CELL && (
                    <span className="calendar-more">+{dayRuns.length - RUNS_PER_CELL} more</span>
                  )}
                </button>
              );
            })}
          </div>
        ))}
      </div>

      {usedSectorIds.size > 0 && (
        <ul className="calendar-legend" aria-label="Sectors">
          {sectors
            .filter((s) => usedSectorIds.has(s.id))
            .map((s) => (
              <li key={s.id}>
                <span className="calendar-swatch" style={{ '--run-colour': sectorColour(sectors, s.id) }} />
                {s.name}
              </li>
            ))}
          <li>
            <span className="calendar-swatch pending" />
            Waiting for approval
          </li>
        </ul>
      )}

      {selectedDay && (
        <section className="calendar-details" aria-live="polite">
          <h3>{selectedDay.toLocaleDateString(undefined, { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })}</h3>
          {selectedRuns.length === 0 ? (
            <p className="muted small">No autobuy on this day.</p>
          ) : (
            <ul className="calendar-detail-list">
              {selectedRuns.map((run) => (
                <li key={`${run.settingId}-${run.runsOn}`} style={{ '--run-colour': sectorColour(sectors, run.sectorId) }}>
                  <strong>{formatTime(run.runsOn)}</strong>
                  <div>
                    <span className="to-buy-name">{run.displayName}</span>{' '}
                    {run.status === 'Pending' && <Badge tone="mock">Waiting for approval</Badge>}
                    <div className="muted small">
                      {run.sectorName} · {run.scheduleText}
                    </div>
                    <div className="muted small">
                      {run.itemNames.length > 0 ? run.itemNames.join(', ') : 'Its items were removed.'}
                    </div>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>
      )}
    </Modal>
  );
}
