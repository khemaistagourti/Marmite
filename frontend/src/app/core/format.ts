/** Formate une durée en millisecondes : « 12:34 » ou « 3:12:34 ». */
export function formatDuration(ms: number): string {
  const total = Math.max(0, Math.floor(ms / 1000));
  const h = Math.floor(total / 3600);
  const m = Math.floor((total % 3600) / 60);
  const s = total % 60;
  const pad = (n: number) => String(n).padStart(2, '0');
  return h > 0 ? `${h}:${pad(m)}:${pad(s)}` : `${pad(m)}:${pad(s)}`;
}

export function mapsLink(point: { latitude: number; longitude: number }): string {
  return `https://www.openstreetmap.org/?mlat=${point.latitude}&mlon=${point.longitude}#map=17/${point.latitude}/${point.longitude}`;
}

/** Valeur `datetime-local` (heure locale) pour une date. */
export function toLocalInput(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

/**
 * Libellé d'un créneau de retrait. Même jour : « le 7 déc., de 12:00 à 14:00 » ;
 * sur plusieurs jours : « du 7 déc. 12:00 au 5 janv. 14:00 » (jamais deux heures identiques sans date).
 */
export function formatPickupWindow(from: string | Date, to: string | Date, locale = 'fr-FR'): string {
  const a = new Date(from);
  const b = new Date(to);
  const day = new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short' });
  const time = new Intl.DateTimeFormat(locale, { hour: '2-digit', minute: '2-digit' });
  const sameDay = a.toDateString() === b.toDateString();

  return sameDay
    ? `le ${day.format(a)}, de ${time.format(a)} à ${time.format(b)}`
    : `du ${day.format(a)} ${time.format(a)} au ${day.format(b)} ${time.format(b)}`;
}
