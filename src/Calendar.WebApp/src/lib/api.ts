export interface MeetingType {
  id: number;
  name: string;
  description: string | null;
  durationMinutes: number;
}

export interface AvailabilityWindow {
  id: number;
  startUtc: string;
  endUtc: string;
}

export interface Booking {
  id: number;
  startUtc: string;
  durationMinutes: number;
  guestName: string;
  meetingTypeId: number;
  meetingTypeName: string;
}

export const ALLOWED_DURATIONS_MINUTES = [15, 30, 45, 60, 90, 120] as const;

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    message: string,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

const TOKEN_STORAGE_KEY = "calendar.owner-token";

export function getOwnerToken(): string | null {
  return localStorage.getItem(TOKEN_STORAGE_KEY);
}

export function setOwnerToken(token: string): void {
  localStorage.setItem(TOKEN_STORAGE_KEY, token);
}

export function clearOwnerToken(): void {
  localStorage.removeItem(TOKEN_STORAGE_KEY);
}

interface RequestOptions {
  method?: "GET" | "POST" | "PUT" | "DELETE";
  body?: unknown;
  owner?: boolean;
}

async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers: Record<string, string> = {};
  if (options.body !== undefined) {
    headers["Content-Type"] = "application/json";
  }
  const token = getOwnerToken();
  if (options.owner && token) {
    headers["Authorization"] = `Bearer ${token}`;
  }

  const response = await fetch(`/api${path}`, {
    method: options.method ?? "GET",
    headers,
    body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
  });

  if (response.status === 401) {
    clearOwnerToken();
    throw new ApiError(401, "Неверный или отсутствующий токен владельца.");
  }
  if (!response.ok) {
    throw new ApiError(response.status, `Запрос завершился с ошибкой ${response.status}.`);
  }
  if (response.status === 204) {
    return undefined as T;
  }
  return (await response.json()) as T;
}

export const api = {
  listMeetingTypes: () => request<MeetingType[]>("/meeting-types"),

  getSlots: (meetingTypeId: number) => request<string[]>(`/meeting-types/${meetingTypeId}/slots`),

  createBooking: (meetingTypeId: number, startUtc: string, guestName: string) =>
    request<Booking>("/bookings", { method: "POST", body: { meetingTypeId, startUtc, guestName } }),

  createMeetingType: (name: string, description: string | null, durationMinutes: number) =>
    request<MeetingType>("/meeting-types", {
      method: "POST",
      body: { name, description, durationMinutes },
      owner: true,
    }),

  deleteMeetingType: (id: number) =>
    request<void>(`/meeting-types/${id}`, { method: "DELETE", owner: true }),

  listWindows: () => request<AvailabilityWindow[]>("/availability-windows", { owner: true }),

  createWindow: (startUtc: string, endUtc: string) =>
    request<AvailabilityWindow>("/availability-windows", {
      method: "POST",
      body: { startUtc, endUtc },
      owner: true,
    }),

  deleteWindow: (id: number) =>
    request<void>(`/availability-windows/${id}`, { method: "DELETE", owner: true }),

  listUpcoming: () => request<Booking[]>("/bookings/upcoming", { owner: true }),
};
