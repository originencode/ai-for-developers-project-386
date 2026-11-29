import { useCallback, useEffect, useMemo, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ApiError, api, type Booking, type MeetingType } from "@/lib/api";
import { formatDateTime, formatTime } from "@/lib/format";
import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";

function dayKey(date: Date): string {
  return `${date.getFullYear()}-${date.getMonth()}-${date.getDate()}`;
}

export default function BookPage() {
  const navigate = useNavigate();
  const meetingTypeId = Number(useParams().typeId);

  const [meetingType, setMeetingType] = useState<MeetingType | null>(null);
  const [notFound, setNotFound] = useState(false);
  const [slots, setSlots] = useState<string[] | null>(null);
  const [selectedDay, setSelectedDay] = useState<Date | undefined>();
  const [selectedSlot, setSelectedSlot] = useState<string | null>(null);
  const [guestName, setGuestName] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [booked, setBooked] = useState<Booking | null>(null);

  useEffect(() => {
    api.listMeetingTypes().then(
      (types) => {
        const found = types.find((type) => type.id === meetingTypeId) ?? null;
        setMeetingType(found);
        setNotFound(!found);
      },
      () => setError("Не удалось загрузить тип встречи."),
    );
  }, [meetingTypeId]);

  const loadSlots = useCallback(() => {
    api
      .getSlots(meetingTypeId)
      .then(setSlots, () => setError("Не удалось загрузить свободное время."));
  }, [meetingTypeId]);

  useEffect(loadSlots, [loadSlots]);

  const slotsByDay = useMemo(() => {
    const map = new Map<string, string[]>();
    for (const slot of slots ?? []) {
      const key = dayKey(new Date(slot));
      map.set(key, [...(map.get(key) ?? []), slot]);
    }
    return map;
  }, [slots]);

  const daySlots = selectedDay ? (slotsByDay.get(dayKey(selectedDay)) ?? []) : [];

  const submit = async () => {
    if (!meetingType || !selectedSlot) {
      return;
    }
    setSubmitting(true);
    setError(null);
    try {
      setBooked(await api.createBooking(meetingType.id, selectedSlot, guestName.trim()));
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        setError("Этот слот только что заняли. Выберите другое время.");
        setSelectedSlot(null);
        loadSlots();
      } else {
        setError("Не удалось записаться. Попробуйте ещё раз.");
      }
    } finally {
      setSubmitting(false);
    }
  };

  if (booked && meetingType) {
    return (
      <main className="mx-auto flex min-h-screen w-full max-w-xl flex-col justify-center gap-6 p-6">
        <Card>
          <CardHeader>
            <CardTitle>Вы записаны</CardTitle>
            <CardDescription>{meetingType.name}</CardDescription>
          </CardHeader>
          <CardContent className="flex flex-col gap-4">
            <p>{formatDateTime(booked.startUtc)}</p>
            <Button onClick={() => navigate("/")}>На главную</Button>
          </CardContent>
        </Card>
      </main>
    );
  }

  return (
    <main className="mx-auto flex min-h-screen w-full max-w-3xl flex-col gap-6 p-6">
      <header className="flex items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold">{meetingType?.name ?? "Запись на встречу"}</h1>
          {meetingType && (
            <p className="text-muted-foreground text-sm">{meetingType.durationMinutes} минут</p>
          )}
        </div>
        <Button variant="ghost" onClick={() => navigate("/")}>
          Назад
        </Button>
      </header>

      {notFound && <p>Тип встречи не найден.</p>}
      {error && <p className="text-destructive">{error}</p>}
      {!notFound && slots !== null && slots.length === 0 && (
        <p>Свободного времени в ближайшие 14 дней нет.</p>
      )}

      {!notFound && (
        <div className="flex flex-col gap-6 sm:flex-row">
          <Card>
            <CardContent>
              <Calendar
                mode="single"
                selected={selectedDay}
                onSelect={(day) => {
                  setSelectedDay(day);
                  setSelectedSlot(null);
                }}
                disabled={(date) => slots !== null && !slotsByDay.has(dayKey(date))}
              />
            </CardContent>
          </Card>

          <div className="flex flex-1 flex-col gap-4">
            {daySlots.length > 0 && (
              <div className="grid grid-cols-3 gap-2">
                {daySlots.map((slot) => (
                  <Button
                    key={slot}
                    variant={selectedSlot === slot ? "default" : "outline"}
                    onClick={() => setSelectedSlot(slot)}
                  >
                    {formatTime(slot)}
                  </Button>
                ))}
              </div>
            )}
            {selectedDay && daySlots.length === 0 && <p>На этот день свободного времени нет.</p>}

            {selectedSlot && (
              <div className="flex flex-col gap-3">
                <Label htmlFor="guest-name">Ваше имя</Label>
                <Input
                  id="guest-name"
                  value={guestName}
                  onChange={(event) => setGuestName(event.target.value)}
                  placeholder="Иван"
                  maxLength={100}
                />
                <Button disabled={!guestName.trim() || submitting} onClick={submit}>
                  Записаться на {formatTime(selectedSlot)}
                </Button>
              </div>
            )}
          </div>
        </div>
      )}
    </main>
  );
}
