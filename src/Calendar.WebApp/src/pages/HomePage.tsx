import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { api, type MeetingType } from "@/lib/api";
import { Button } from "@/components/ui/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardFooter,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";

export default function HomePage() {
  const navigate = useNavigate();
  const [meetingTypes, setMeetingTypes] = useState<MeetingType[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api
      .listMeetingTypes()
      .then(setMeetingTypes, () => setError("Не удалось загрузить типы встреч."));
  }, []);

  return (
    <main className="mx-auto flex min-h-screen w-full max-w-3xl flex-col gap-6 p-6">
      <header className="flex items-center justify-between gap-4">
        <h1 className="text-2xl font-semibold">Запись на встречу</h1>
        <Button variant="ghost" onClick={() => navigate("/owner")}>
          Владельцу
        </Button>
      </header>

      {error && <p className="text-destructive">{error}</p>}
      {meetingTypes === null && !error && <p>Загрузка…</p>}
      {meetingTypes?.length === 0 && <p>Пока нет ни одного типа встреч.</p>}

      <div className="grid gap-4 sm:grid-cols-2">
        {meetingTypes?.map((meetingType) => (
          <Card key={meetingType.id}>
            <CardHeader>
              <CardTitle>{meetingType.name}</CardTitle>
              {meetingType.description && (
                <CardDescription>{meetingType.description}</CardDescription>
              )}
            </CardHeader>
            <CardContent>
              <span className="text-muted-foreground text-sm">
                {meetingType.durationMinutes} минут
              </span>
            </CardContent>
            <CardFooter>
              <Button className="w-full" onClick={() => navigate(`/book/${meetingType.id}`)}>
                Выбрать время
              </Button>
            </CardFooter>
          </Card>
        ))}
      </div>
    </main>
  );
}
