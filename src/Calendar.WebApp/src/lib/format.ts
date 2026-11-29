// API returns UTC instants (ADR-0002); display happens in the browser's local timezone.
const dateTimeFormatter = new Intl.DateTimeFormat("ru-RU", {
  dateStyle: "full",
  timeStyle: "short",
});

const timeFormatter = new Intl.DateTimeFormat("ru-RU", { timeStyle: "short" });

export function formatDateTime(isoUtc: string): string {
  return dateTimeFormatter.format(new Date(isoUtc));
}

export function formatTime(isoUtc: string): string {
  return timeFormatter.format(new Date(isoUtc));
}

export function formatInterval(startIsoUtc: string, durationMinutes: number): string {
  const start = new Date(startIsoUtc);
  const end = new Date(start.getTime() + durationMinutes * 60_000);
  return `${timeFormatter.format(start)}–${timeFormatter.format(end)}`;
}
