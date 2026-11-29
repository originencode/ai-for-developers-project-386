import { useCallback, useEffect, useState } from "react";
import { ALLOWED_DURATIONS_MINUTES, ApiError, api, type MeetingType } from "@/lib/api";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";

export function MeetingTypesTab({ onUnauthorized }: { onUnauthorized: () => void }) {
  const [meetingTypes, setMeetingTypes] = useState<MeetingType[] | null>(null);
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [duration, setDuration] = useState("30");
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
      .listMeetingTypes()
      .then(setMeetingTypes, (e: unknown) => handleError(e, "Не удалось загрузить типы встреч."));
  }, [handleError]);

  useEffect(load, [load]);

  const create = async () => {
    setBusy(true);
    setError(null);
    try {
      await api.createMeetingType(name.trim(), description.trim() || null, Number(duration));
      setName("");
      setDescription("");
      load();
    } catch (e) {
      handleError(e, "Не удалось создать тип встречи.");
    } finally {
      setBusy(false);
    }
  };

  const remove = async (id: number) => {
    setError(null);
    try {
      await api.deleteMeetingType(id);
      load();
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        setError("Нельзя удалить тип встречи: у него есть бронирования.");
      } else {
        handleError(e, "Не удалось удалить тип встречи.");
      }
    }
  };

  return (
    <div className="flex flex-col gap-6 pt-4">
      <Card>
        <CardHeader>
          <CardTitle>Новый тип встречи</CardTitle>
        </CardHeader>
        <CardContent className="flex flex-col gap-3">
          <Label htmlFor="meeting-type-name">Название</Label>
          <Input
            id="meeting-type-name"
            value={name}
            onChange={(event) => setName(event.target.value)}
            placeholder="Вводный звонок"
            maxLength={100}
          />
          <Label htmlFor="meeting-type-description">Описание (необязательно)</Label>
          <Input
            id="meeting-type-description"
            value={description}
            onChange={(event) => setDescription(event.target.value)}
            maxLength={500}
          />
          <Label htmlFor="meeting-type-duration">Длительность</Label>
          <Select value={duration} onValueChange={(value) => setDuration(String(value))}>
            <SelectTrigger id="meeting-type-duration" className="w-full">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {ALLOWED_DURATIONS_MINUTES.map((minutes) => (
                <SelectItem key={minutes} value={String(minutes)}>
                  {minutes} минут
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
          {error && <p className="text-destructive text-sm">{error}</p>}
          <Button
            className="self-start"
            disabled={!name.trim() || busy}
            onClick={() => void create()}
          >
            Создать
          </Button>
        </CardContent>
      </Card>

      {meetingTypes?.length === 0 && <p>Типов встреч пока нет.</p>}
      {meetingTypes && meetingTypes.length > 0 && (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Название</TableHead>
              <TableHead>Длительность</TableHead>
              <TableHead>Описание</TableHead>
              <TableHead />
            </TableRow>
          </TableHeader>
          <TableBody>
            {meetingTypes.map((meetingType) => (
              <TableRow key={meetingType.id}>
                <TableCell>{meetingType.name}</TableCell>
                <TableCell>{meetingType.durationMinutes} мин</TableCell>
                <TableCell className="text-muted-foreground">{meetingType.description}</TableCell>
                <TableCell className="text-right">
                  <Button
                    variant="destructive"
                    size="sm"
                    onClick={() => void remove(meetingType.id)}
                  >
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
