const dateTimeFormat = new Intl.DateTimeFormat('uk-UA', {
  day: 'numeric',
  month: 'long',
  hour: '2-digit',
  minute: '2-digit',
});

const dateTimeWithYearFormat = new Intl.DateTimeFormat('uk-UA', {
  day: 'numeric',
  month: 'long',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
});

/** Local date and time for "updated at" labels: «9 листопада о 08:00». */
export function formatDateTime(iso: string): string {
  return dateTimeFormat.format(new Date(iso));
}

/** Local date and time with the year, e.g. the title of a saved cart: «24 листопада 2026 р. о 20:45». */
export function formatDateTimeWithYear(iso: string): string {
  return dateTimeWithYearFormat.format(new Date(iso));
}
