# Room Booking API

A small .NET 10 minimal API for booking meeting rooms: create rooms, book them,
and get a clear answer when two bookings try to take the same room at the same
time. Entity Framework Core with SQLite, so it runs with no database server.

It exists to be read as much as run: the interesting part is the overlap rule,
the way times are handled, and the pipeline in `.github/workflows/`.

## Try it

```bash
dotnet run --project src/RoomBooking.Api
```

The API listens on `http://localhost:5000` (or whatever the console prints) and
creates its SQLite file on first start. In another terminal:

```bash
# create a room
curl -X POST http://localhost:5000/rooms \
  -H 'Content-Type: application/json' \
  -d '{"name":"Boardroom","capacity":8}'

# book it
curl -X POST http://localhost:5000/bookings \
  -H 'Content-Type: application/json' \
  -d '{"roomId":1,"title":"Sprint planning","organizer":"mohamed",
       "startsAt":"2026-12-20T09:00:00Z","endsAt":"2026-12-20T10:00:00Z"}'

# try to take the same slot
curl -X POST http://localhost:5000/bookings \
  -H 'Content-Type: application/json' \
  -d '{"roomId":1,"title":"Clash","organizer":"mohamed",
       "startsAt":"2026-12-20T09:30:00Z","endsAt":"2026-12-20T10:30:00Z"}'
# -> 409, "Room 1 is already booked from 2026-12-20T09:00:00.0000000Z to ..."
```

## Run the tests

```bash
dotnet test
```

24 tests, no mocks. Each test class hosts the real API in memory
(`WebApplicationFactory`) against a throwaway SQLite file, so the tests go
through routing, model binding, validation and EF Core exactly as a real request
does. Most of them are about the overlap rule and the validation rules.

## Run it in Docker

```bash
docker build -t room-booking-api .
docker run --rm -p 10000:10000 room-booking-api
```

Two stages: the SDK image builds and publishes, the ASP.NET runtime image runs
the result, so the shipped image has no compiler or SDK in it.

## Endpoints

| Method | Route | What it does |
| --- | --- | --- |
| `GET` | `/health` | `{"status":"ok"}`, or `503` if the database cannot be reached |
| `GET` | `/version` | Commit the running container was built from, for deploy checks |
| `GET` | `/rooms` | All rooms, by name |
| `GET` | `/rooms/{id}` | One room, `404` if unknown |
| `POST` | `/rooms` | Create a room |
| `GET` | `/bookings` | Bookings, filterable by `roomId`, `from`, `to` |
| `GET` | `/bookings/{id}` | One booking, with its room name |
| `POST` | `/bookings` | Create a booking |
| `DELETE` | `/bookings/{id}` | Cancel a booking, `204` on success |

Errors are RFC 9457 problem details. Validation failures are `400` with an
`errors` object keyed by field name. A clash is `409`.

## Decisions worth explaining

**Two bookings of the same room cannot overlap.** Two intervals clash when each
one starts before the other ends:

```
existing.StartsAt < new.EndsAt && new.StartsAt < existing.EndsAt
```

Intervals are half open, `[start, end)`, so `09:00-10:00` and `10:00-11:00` do
not clash. Back-to-back meetings are the normal case in an office, and a closed
interval would reject them. This is the one rule the whole service exists for, so
it has the most tests: exact overlap, back-to-back in both directions, one
booking swallowing another, one booking inside another, and the same time in a
different room.

**A clash is `409 Conflict`, not `400 Bad Request`.** The request is well formed;
it just cannot be satisfied in the current state of the server. A `400` tells the
caller to fix the request, a `409` tells it the resource is busy. The response
names the booking that is in the way, so the caller can show something useful
instead of "conflict".

**Times are UTC everywhere.** The API accepts any ISO 8601 offset and stores the
UTC instant. SQLite has no date/time type: it stores text and hands the value
back with `DateTimeKind.Unspecified`. Without care, converting that to a
`DateTimeOffset` assumes the server's local offset and shifts every time by the
host's timezone. `BookingDbContext` therefore attaches a value converter that
writes UTC and reads the value back as `DateTimeKind.Utc`. The tests do not catch
this on a UTC build agent, which is why it is written down here.

**SQLite with `EnsureCreated`, not migrations.** The point of this repository is
that `dotnet run` works on a clean machine with nothing installed. Migrations
would be the right call for a service that keeps its data; they would also mean
committing the first migration and running `dotnet ef` to change anything. It is
a deliberate trade, and the first thing to change before this holds real data.

**Validation is explicit.** The request records have nullable strings, and two
small static classes check them. No attribute scanning, no filter pipeline: the
rules are in one file you can read in a minute, and the error keys line up with
the JSON field names. Room existence is checked in the endpoint because it needs
the database, and it comes back as a validation error on `roomId` rather than a
`404`, since the caller is posting a booking, not a room.

**Known gap: the check-then-insert race.** The overlap check reads, then inserts.
Two requests that arrive at the same moment can both pass the check and both be
saved. A unique index cannot express "no overlapping ranges"; closing this needs
either a serializable transaction around the check and the insert, or a database
that can enforce it, such as PostgreSQL with an exclusion constraint on
`tstzrange`. It is not closed here because it needs a decision about which
database this ends up on, and pretending it is solved would be worse than saying
so.

**No authentication.** Anyone who can reach the API can book a room. That is
fine for a portfolio piece and wrong for an office, and the fix is an
authorization policy on the write endpoints, not a middleware someone drops in.

## The pipeline

`.github/workflows/pipeline.yml` runs on every pull request, every push to
`main`, every `v*` tag, and on demand:

| Trigger | Build and test | Deploy staging | Deploy production |
| --- | --- | --- | --- |
| Pull request | yes | no | no |
| Push to `main` | yes | yes, once deploys are on | no |
| Tag `v*` | yes | no | yes, after approval |
| Manual run | yes | no | yes, after approval |

Build and test restores, builds with `-warnaserror`, runs the xUnit suite, keeps
the `.trx` results and the published output as artifacts.

Production is a GitHub environment with required reviewers, so the job stops and
waits for a person. The deploy itself posts to a Render deploy hook, then polls
`/version` until the live container reports the commit that was just pushed.
That last step is the difference between "the pipeline said it deployed" and
"the thing serving traffic is the code I merged".

`.github/workflows/rollback.yml` is manual: pick `staging` or `production`, paste
a full commit SHA, and it redeploys that commit and verifies it went live.
Production still waits for approval.

**Deploys are switched off until you configure them.** Both workflows check the
repository variable `RENDER_DEPLOY_ENABLED`. While it is unset, the deploy jobs
are skipped and a push to `main` still builds and tests green, instead of failing
on a missing secret. To turn deploys on:

1. Create the two Render services (staging and production) from this repository,
   using the `Dockerfile`.
2. Add repository secrets `RENDER_STAGING_API_HOOK` and `RENDER_PROD_API_HOOK`
   with their deploy hook URLs.
3. Set the repository variable `RENDER_DEPLOY_ENABLED` to `true`.
4. Optional but recommended: add required reviewers to the `production`
   environment under Settings, Environments.

The staging and production hostnames in the workflow
(`roombooking-api-staging.onrender.com`, `roombooking-api.onrender.com`) are
placeholders. Change them to the real Render URLs when the services exist.

Note that Render's free tier has an ephemeral filesystem, so the SQLite file is
lost on every deploy and on every idle restart. That is acceptable for a demo
that shows the API working. Real use needs a managed database, which is the same
decision as moving off `EnsureCreated`.

## Layout

```
src/RoomBooking.Api/
  Program.cs              host, database registration, endpoint mapping
  Domain/                 Room and Booking entities
  Data/BookingDbContext.cs  the model, indexes and the UTC converter
  Contracts/              request and response records
  Validation/             the shape checks, one file per entity
  Endpoints/              rooms, bookings, health and version
tests/RoomBooking.Api.Tests/
  ApiFactory.cs           hosts the API against a temp SQLite file
  BookingOverlapTests.cs  the overlap rule
  BookingValidationTests.cs  the validation rules
  RoomsAndHealthTests.cs  rooms, health, filtering
.github/workflows/        pipeline and rollback
Directory.Build.props     warnings are errors, analyzers on, for every project
.editorconfig             formatting and per-rule severities, shared with the IDE
Dockerfile                two-stage build
```

## Standards

`Directory.Build.props` and `.editorconfig` are the two halves of one standard:
the props file makes warnings fail the build, the editorconfig decides what
counts as a warning and applies the same rules in the IDE. Test projects are
exempt from warnings-as-errors on purpose, because strictness in test code
teaches people to fight the tests instead of writing them.

## What I would do next

- Close the overlap race with a serializable transaction, and test it.
- Move to EF Core migrations and a managed database, then drop `EnsureCreated`.
- Add authentication and an owner on each booking, so cancelling is authorized.
- Add paging to `/bookings` before the table grows.
