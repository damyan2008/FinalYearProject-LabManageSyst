// Shared bits for autobuy settings (panel, form and calendar).

// Same names the API uses for System.DayOfWeek. The week starts on Monday.
export const WEEKDAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];

export const FREQUENCIES = {
  Weekly: 'Every week',
  Monthly: 'Every month',
};

/** The browser's IANA time zone, e.g. "Europe/Sofia" (the server runs the schedule in it). */
export function browserTimeZone() {
  return Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC';
}

/** "Mon, 22 Dec, 09:00" in the viewer's own time. */
export function formatRun(value) {
  return new Date(value).toLocaleString(undefined, {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
  });
}

/** "09:00" in the viewer's own time. */
export function formatTime(value) {
  return new Date(value).toLocaleTimeString(undefined, { hour: '2-digit', minute: '2-digit' });
}

/** The schedule text, plus the setting's time zone when it isn't the viewer's. */
export function scheduleLabel(setting) {
  return setting.timeZone === browserTimeZone()
    ? setting.scheduleText
    : `${setting.scheduleText} (${setting.timeZone} time)`;
}

// Calendar colours per sector (in the order the sectors are listed), soft enough for text on top.
const SECTOR_COLOURS = ['#fe6e00', '#2563eb', '#16a34a', '#9333ea', '#db2777', '#0891b2', '#ca8a04', '#64748b'];

export function sectorColour(sectors, sectorId) {
  const index = sectors.findIndex((s) => s.id === sectorId);
  return SECTOR_COLOURS[(index < 0 ? 0 : index) % SECTOR_COLOURS.length];
}
