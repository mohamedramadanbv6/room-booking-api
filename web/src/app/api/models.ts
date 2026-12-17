/**
 * The shapes the API answers with. They mirror `RoomBooking.Api.Contracts` on the
 * server: if you change one, change the other, and the compiler here will tell
 * you what else broke.
 */
export interface Room {
  id: number;
  name: string;
  capacity: number;
}

export interface Booking {
  id: number;
  roomId: number;
  roomName: string;
  title: string;
  organizer: string;
  /** ISO 8601 in UTC, for example 2026-12-20T09:00:00+00:00. */
  startsAt: string;
  endsAt: string;
}

export interface CreateRoomBody {
  name: string;
  capacity: number;
}

export interface CreateBookingBody {
  roomId: number;
  title: string;
  organizer: string;
  startsAt: string;
  endsAt: string;
}

/** RFC 9457 problem details: what the API sends when a request fails. */
export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}
