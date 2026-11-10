const dateTimeFormat = new Intl.DateTimeFormat('uk-UA', {
  day: 'numeric',
  month: 'long',
  hour: '2-digit',
  minute: '2-digit',
});

/** Local date and time for "updated at" labels: «9 листопада о 08:00». */
export function formatDateTime(iso: string): string {
  return dateTimeFormat.format(new Date(iso));
}
