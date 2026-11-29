import { useCallback, useEffect, useState } from "react";
import { ApiError, api, type Booking } from "@/lib/api";
import { formatDateTime, formatInterval } from "@/lib/format";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";

export function UpcomingTab({ onUnauthorized }: { onUnauthorized: () => void }) {
  const [bookings, setBookings] = useState<Booking[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(() => {
    api.listUpcoming().then(setBookings, (e: unknown) => {
      if (e instanceof ApiError && e.status === 401) {
        onUnauthorized();
      } else {
        setError("Не удалось загрузить предстоящие встречи.");
      }
    });
  }, [onUnauthorized]);

  useEffect(load, [load]);

  return (
    <div className="flex flex-col gap-4 pt-4">
      {error && <p className="text-destructive text-sm">{error}</p>}
      {bookings?.length === 0 && <p>Предстоящих встреч нет.</p>}
      {bookings && bookings.length > 0 && (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Дата</TableHead>
              <TableHead>Время</TableHead>
              <TableHead>Тип встречи</TableHead>
              <TableHead>Гость</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {bookings.map((booking) => (
              <TableRow key={booking.id}>
                <TableCell>{formatDateTime(booking.startUtc)}</TableCell>
                <TableCell>{formatInterval(booking.startUtc, booking.durationMinutes)}</TableCell>
                <TableCell>{booking.meetingTypeName}</TableCell>
                <TableCell>{booking.guestName}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      )}
    </div>
  );
}
