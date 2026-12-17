import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Booking, ProblemDetails, Room } from './api/models';
import { RoomBookingApi } from './api/room-booking-api';
import { apiBaseUrl } from './config';
import { toLocalInput, toUtcIso } from './datetime';

@Component({
  selector: 'app-root',
  imports: [FormsModule, DatePipe],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App implements OnInit {
  private readonly api = inject(RoomBookingApi);

  protected readonly apiUrl = apiBaseUrl;
  protected readonly rooms = signal<Room[]>([]);
  protected readonly bookings = signal<Booking[]>([]);
  protected readonly notice = signal<string | null>(null);
  protected readonly problem = signal<string | null>(null);
  protected readonly fieldErrors = signal<Record<string, string[]>>({});
  protected readonly commit = signal('local');
  protected readonly loading = signal(false);

  protected roomForm = { name: '', capacity: 8 };
  protected bookingForm = { roomId: null as number | null, title: '', organizer: '', startsAt: '', endsAt: '' };

  public ngOnInit(): void {
    this.prefillSlot();
    this.refresh();
    this.loadVersion();
  }

  /** Loads rooms and bookings again. Called on start and after every change. */
  protected refresh(): void {
    this.loading.set(true);

    this.api.listRooms().subscribe({
      next: (rooms) => this.rooms.set(rooms),
      error: (error: unknown) => this.showProblem(error),
    });

    this.api.listBookings().subscribe({
      next: (bookings) => {
        this.bookings.set(bookings);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.showProblem(error);
      },
    });
  }

  protected createRoom(): void {
    this.clearMessages();

    this.api.createRoom({ name: this.roomForm.name, capacity: Number(this.roomForm.capacity) }).subscribe({
      next: (room) => {
        this.notice.set(`Room "${room.name}" created.`);
        this.roomForm = { name: '', capacity: 8 };
        this.refresh();
      },
      error: (error: unknown) => this.showProblem(error),
    });
  }

  protected createBooking(): void {
    this.clearMessages();

    const form = this.bookingForm;
    if (form.roomId === null) {
      this.problem.set('Pick a room first.');
      return;
    }

    this.api
      .createBooking({
        roomId: form.roomId,
        title: form.title,
        organizer: form.organizer,
        // The form holds a local wall-clock time; the API stores the instant.
        startsAt: toUtcIso(form.startsAt),
        endsAt: toUtcIso(form.endsAt),
      })
      .subscribe({
        next: (booking) => {
          this.notice.set(`Booked "${booking.title}" in ${booking.roomName}.`);
          this.bookingForm = { ...form, title: '' };
          this.refresh();
        },
        error: (error: unknown) => this.showProblem(error),
      });
  }

  protected cancel(booking: Booking): void {
    this.clearMessages();

    this.api.cancelBooking(booking.id).subscribe({
      next: () => {
        this.notice.set(`Cancelled "${booking.title}".`);
        this.refresh();
      },
      error: (error: unknown) => this.showProblem(error),
    });
  }

  protected fieldError(field: string): string | null {
    return this.fieldErrors()[field]?.[0] ?? null;
  }

  protected dismiss(): void {
    this.clearMessages();
  }

  private clearMessages(): void {
    this.notice.set(null);
    this.problem.set(null);
    this.fieldErrors.set({});
  }

  private showProblem(error: unknown): void {
    if (error instanceof HttpErrorResponse) {
      const problem = error.error as ProblemDetails | null;
      this.fieldErrors.set(problem?.errors ?? {});
      this.problem.set(problem?.detail ?? problem?.title ?? error.message);
      return;
    }

    this.problem.set('Something went wrong. Check that the API is running and reachable.');
  }

  private loadVersion(): void {
    fetch('version.json')
      .then((response) => (response.ok ? response.json() : Promise.reject(new Error('no version.json'))))
      .then((version: { commit?: string }) => this.commit.set(version.commit ?? 'local'))
      .catch(() => this.commit.set('local'));
  }

  /** Opens the booking form on the next full hour, so there is less to type. */
  private prefillSlot(): void {
    const start = new Date();
    start.setMinutes(0, 0, 0);
    start.setHours(start.getHours() + 1);

    const end = new Date(start.getTime() + 60 * 60 * 1000);

    this.bookingForm.startsAt = toLocalInput(start);
    this.bookingForm.endsAt = toLocalInput(end);
  }
}
