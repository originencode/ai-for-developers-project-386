import { useCallback, useEffect, useState } from "react";
import { ApiError, api, type AvailabilityWindow } from "@/lib/api";
import { formatDateTime, formatTime } from "@/lib/format";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";

export function WindowsTab({ onUnauthorized }: { onUnauthorized: () => void }) {
  const [windows, setWindows] = useState<AvailabilityWindow[] | null>(null);
  const [start, setStart] = useState("");
  const [end, setEnd] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const handleError = useCallback(
    (e: unknown, fallback: string) => {
      if (e instanceof ApiError && e.status === 401) {
        onUnauthorized();
      } else {
        setError(fallback);
      }
    },
    [onUnauthorized],
  );

  const load = useCallback(() => {
    api
      .listWindows()
      .then(setWindows, (e: unknown) => handleError(e, "Не удалось загрузить окна доступности."));
  }, [handleError]);

  useEffect(load, [load]);

  const create = async () => {
    if (new Date(start) >= new Date(end)) {
      setError("Начало окна должно быть раньше конца.");
      return;
    }
    setBusy(true);
    setError(null);
    try {
      // datetime-local gives local browser time; the API speaks UTC (ADR-0002).
      await api.createWindow(new Date(start).toISOString(), new Date(end).toISOString());
      setStart("");
      setEnd("");
      load();
    } catch (e) {
      handleError(e, "Не удалось создать окно доступности.");
    } finally {
      setBusy(false);
    }
  };

  const remove = async (id: number) => {
    setError(null);
    try {
      await api.deleteWindow(id);
      load();
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        setError("Нельзя удалить окно: внутри него есть бронирования.");
      } else {
        handleError(e, "Не удалось удалить окно доступности.");
      }
    }
  };

  return (
    <div className="flex flex-col gap-6 pt-4">
      <Card>
        <CardHeader>
          <CardTitle>Новое окно доступности</CardTitle>
        </CardHeader>
        <CardContent className="flex flex-col gap-3">
          <Label htmlFor="window-start">Начало</Label>
          <Input
            id="window-start"
            type="datetime-local"
            value={start}
            onChange={(event) => setStart(event.target.value)}
          />
          <Label htmlFor="window-end">Конец</Label>
          <Input
            id="window-end"
            type="datetime-local"
            value={end}
            onChange={(event) => setEnd(event.target.value)}
          />
          {error && <p className="text-destructive text-sm">{error}</p>}
          <Button
            className="self-start"
            disabled={!start || !end || busy}
            onClick={() => void create()}
          >
            Опубликовать
          </Button>
        </CardContent>
      </Card>

      {windows?.length === 0 && <p>Окон доступности пока нет.</p>}
      {windows && windows.length > 0 && (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Начало</TableHead>
              <TableHead>Конец</TableHead>
              <TableHead />
            </TableRow>
          </TableHeader>
          <TableBody>
            {windows.map((window) => (
              <TableRow key={window.id}>
                <TableCell>{formatDateTime(window.startUtc)}</TableCell>
                <TableCell>{formatTime(window.endUtc)}</TableCell>
                <TableCell className="text-right">
                  <Button variant="destructive" size="sm" onClick={() => void remove(window.id)}>
                    Удалить
                  </Button>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      )}
    </div>
  );
}
