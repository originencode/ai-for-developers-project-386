import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { ApiError, api, clearOwnerToken, getOwnerToken, setOwnerToken } from "@/lib/api";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { MeetingTypesTab } from "@/pages/owner/MeetingTypesTab";
import { WindowsTab } from "@/pages/owner/WindowsTab";
import { UpcomingTab } from "@/pages/owner/UpcomingTab";

export default function OwnerPage() {
  const navigate = useNavigate();
  const [token, setToken] = useState<string | null>(getOwnerToken());
  const [tokenInput, setTokenInput] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [checking, setChecking] = useState(false);

  const logout = () => {
    clearOwnerToken();
    setToken(null);
  };

  const submitToken = async () => {
    const candidate = tokenInput.trim();
    if (!candidate) {
      return;
    }
    setChecking(true);
    setError(null);
    setOwnerToken(candidate);
    try {
      // Check the token against a protected endpoint before letting the user in.
      await api.listWindows();
      setToken(candidate);
    } catch (e) {
      clearOwnerToken();
      setError(
        e instanceof ApiError && e.status === 401
          ? "Неверный токен."
          : "Не удалось проверить токен.",
      );
    } finally {
      setChecking(false);
    }
  };

  if (!token) {
    return (
      <main className="mx-auto flex min-h-screen w-full max-w-sm flex-col justify-center gap-6 p-6">
        <Card>
          <CardHeader>
            <CardTitle>Раздел владельца</CardTitle>
            <CardDescription>Введите токен владельца, чтобы продолжить.</CardDescription>
          </CardHeader>
          <CardContent className="flex flex-col gap-3">
            <Label htmlFor="owner-token">Токен</Label>
            <Input
              id="owner-token"
              type="password"
              value={tokenInput}
              onChange={(event) => setTokenInput(event.target.value)}
              onKeyDown={(event) => {
                if (event.key === "Enter") {
                  void submitToken();
                }
              }}
            />
            {error && <p className="text-destructive text-sm">{error}</p>}
            <Button disabled={!tokenInput.trim() || checking} onClick={() => void submitToken()}>
              Войти
            </Button>
            <Button variant="ghost" onClick={() => navigate("/")}>
              На главную
            </Button>
          </CardContent>
        </Card>
      </main>
    );
  }

  return (
    <main className="mx-auto flex min-h-screen w-full max-w-4xl flex-col gap-6 p-6">
      <header className="flex items-center justify-between gap-4">
        <h1 className="text-2xl font-semibold">Календарь владельца</h1>
        <div className="flex gap-2">
          <Button variant="ghost" onClick={() => navigate("/")}>
            На сайт
          </Button>
          <Button variant="outline" onClick={logout}>
            Выйти
          </Button>
        </div>
      </header>

      <Tabs defaultValue="meeting-types">
        <TabsList>
          <TabsTrigger value="meeting-types">Типы встреч</TabsTrigger>
          <TabsTrigger value="windows">Окна доступности</TabsTrigger>
          <TabsTrigger value="upcoming">Предстоящие встречи</TabsTrigger>
        </TabsList>
        <TabsContent value="meeting-types">
          <MeetingTypesTab onUnauthorized={logout} />
        </TabsContent>
        <TabsContent value="windows">
          <WindowsTab onUnauthorized={logout} />
        </TabsContent>
        <TabsContent value="upcoming">
          <UpcomingTab onUnauthorized={logout} />
        </TabsContent>
      </Tabs>
    </main>
  );
}
