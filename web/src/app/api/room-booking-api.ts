import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { apiBaseUrl } from '../config';
import { Booking, CreateBookingBody, CreateRoomBody, Room } from './models';

/** One method per endpoint. Nothing else in the app talks to the network. */
@Injectable({ providedIn: 'root' })
export class RoomBookingApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = apiBaseUrl;

  listRooms(): Observable<Room[]> {
    return this.http.get<Room[]>(`${this.baseUrl}/rooms`);
  }

  createRoom(body: CreateRoomBody): Observable<Room> {
    return this.http.post<Room>(`${this.baseUrl}/rooms`, body);
  }

  listBookings(roomId?: number): Observable<Booking[]> {
    const url = roomId === undefined
      ? `${this.baseUrl}/bookings`
      : `${this.baseUrl}/bookings?roomId=${roomId}`;

    return this.http.get<Booking[]>(url);
  }

  createBooking(body: CreateBookingBody): Observable<Booking> {
    return this.http.post<Booking>(`${this.baseUrl}/bookings`, body);
  }

  cancelBooking(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/bookings/${id}`);
  }
}
