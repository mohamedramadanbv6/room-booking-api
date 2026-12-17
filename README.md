# Room Booking: .NET Clean Architecture with an Angular client

A small but complete product: create meeting rooms, book them, and get a clear
answer when two bookings try to take the same room at the same time.

The backend is a .NET 10 API split into the four Clean Architecture layers
(Domain, Application, Infrastructure, Api) with Entity Framework Core and SQLite.
The frontend is an Angular client that calls it. Both are deployed to Render's
free tier by GitHub Actions, with three environments: testing on every merge to
`develop`, staging on every merge to `main`, and production behind a manual
approval.

It exists to be read as much as run: the interesting parts are the layering and
why it is drawn that way, the overlap rule, the way times are handled, and the
pipeline that proves what is live before calling a deploy finished.

Arabic step-by-step guide for the Render part: [RENDER-GUIDE-AR.md](RENDER-GUIDE-AR.md).

## What changed from the first version

| Area | First version | This version |
| --- | --- | --- |
| Backend | one project, `src/RoomBooking.Api` | four projects: `Domain`, `Application`, `Infrastructure`, `Api` |
| Business rules | inside the endpoints | in `Application`, callable without HTTP or a database |
| Database access | `DbContext` used directly by endpoints | repository interfaces in `Application`, EF Core implementations in `Infrastructure` |
| Frontend | none | Angular client in `web/`: rooms, add room, book a slot, bookings, cancel |
| Tests | 24 (HTTP, in-memory server) | the same 24, unchanged, plus 8 use-case tests that need no server (32 on the backend) and 4 client tests |
| Pipeline | build, test, deploy the API | build, test both suites, build the client, deploy API and client, verify both are live |
| Environments | staging and production API | testing, staging and production, each with an API (Docker) and a client (static site) |
| Render setup | click through the dashboard | `render.yaml` Blueprint: six services declared in the repository |
| API address in the client | n/a | `config.js` written at build time, so one build works against any environment |

## Try it locally

You need the .NET 10 SDK and Node 22.

Terminal 1, the API:

```bash
dotnet run --project src/RoomBooking.Api
```

It listens on `http://localhost:5000` and creates its SQLite file on first start.

Terminal 2, the client:

```bash
cd web
npm install
npm start
```

Then open `http://localhost:4200`. The client reads its API address from
`web/public/config.js`, which points at `http://localhost:5000` until you tell it
otherwise.

If you would rather use `curl`:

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

32 tests in two projects on the backend, plus 4 in the client:

- `tests/RoomBooking.Api.Tests` (24). Each test class hosts the real API in
  memory (`WebApplicationFactory`) against a throwaway SQLite file, so the tests
  go through routing, model binding, validation and EF Core exactly as a real
  request does. Most of them are about the overlap rule and the validation rules.
- `tests/RoomBooking.Application.Tests` (8). The same use cases with fake
  repositories: no HTTP, no database, no web server. They run in milliseconds,
  which is the practical payoff of keeping the rules out of the endpoints.

The client has its own tests, for the two time conversions the booking form
depends on (local wall-clock time in, UTC on the wire, back to local on screen):

```bash
cd web
npm test -- --watch=false
```

The client is also built in CI (`npm run build`), which type-checks every template
and fails the pull request if the Angular app does not compile.

## The four layers

```
RoomBooking.Domain          Room, Booking. Plain classes, no attributes, no EF.
     ^
RoomBooking.Application     use cases, validation, Result<T>, repository interfaces
     ^
RoomBooking.Infrastructure  EF Core DbContext, repositories, SQLite, the clock
     ^
RoomBooking.Api             minimal API endpoints, contracts, CORS, hosting
```

The arrow means "may use". Nothing points the other way: the domain does not
know the application exists, the application does not know Entity Framework
exists, and the API does not know SQLite exists. `RoomBooking.Api` is the only
project that references both `Application` and `Infrastructure`, and that is what
makes the API the composition root.

Two consequences worth seeing:

- Swapping SQLite for PostgreSQL means writing a new `Infrastructure` project and
  changing one line in `Program.cs`. No use case changes.
- The rules can be tested without a server. `tests/RoomBooking.Application.Tests`
  runs the booking rules against an in-memory fake in about 40 milliseconds.

### What lives where

| Project | Files | Holds |
| --- | --- | --- |
| `src/RoomBooking.Domain` | `Room.cs`, `Booking.cs` | the data the business is about |
| `src/RoomBooking.Application` | `Bookings/`, `Rooms/`, `Abstractions/`, `Common/Result.cs` | the use cases: validate, check the room, check the slot, save |
| `src/RoomBooking.Infrastructure` | `Persistence/` | the EF Core model, the SQL queries, the SQLite wiring |
| `src/RoomBooking.Api` | `Endpoints/`, `Contracts/`, `Http/ApiMapping.cs`, `Program.cs` | HTTP: routes, wire format, status codes |
| `web/` | Angular 22 standalone components | the client: rooms, booking form, bookings table |

## How one request flows

`POST /bookings` with a slot that is already taken, end to end:

1. `src/RoomBooking.Api/Endpoints/BookingEndpoints.cs` binds the body to
   `CreateBookingRequest` (a record in `Contracts/`). A missing field does not
   fail binding; it arrives as `null` so the use case can report it properly.
2. The endpoint maps that to `CreateBookingCommand` and calls
   `IBookingService.CreateAsync`. The endpoint has no rules of its own.
3. `src/RoomBooking.Application/Bookings/BookingService.cs` runs the use case:
   shape validation (`BookingValidation`), room exists (`IRoomRepository`), slot
   free (`IBookingRepository.FindConflictingAsync`), then saves the entity with
   `CreatedAt` from `TimeProvider`.
4. The use case returns a `Result<BookingDto>`: success, invalid, not found, or
   conflict with a sentence explaining which booking is in the way.
5. `src/RoomBooking.Api/Http/ApiMapping.cs` turns that result into an HTTP
   response. `Invalid` becomes `400` with an `errors` object keyed by field name,
   `Conflict` becomes `409` with problem details, `Success` becomes `201` with a
   `Location` header.
6. `BookingDto` is mapped to `BookingResponse`, the wire contract, and serialised.

Six small steps instead of one big method. Each one can be read, tested and
changed on its own, and the compiler enforces the direction of the arrows.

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
different room. The rule is written once, in the SQL of
`BookingRepository.FindConflictingAsync`, because the answer has to come from the
database and not from a list loaded into memory.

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
this on a UTC build agent, which is why it is written down here. The Angular form
takes a local wall-clock time from `datetime-local`, converts it with
`new Date(...).toISOString()`, and displays answers in the browser's timezone.

**The wire contract is not the use case's model.** `Api/Contracts` holds the
records a client is allowed to depend on. `Application` holds its own DTOs and
commands. The mapping between them is one small file (`Http/ApiMapping.cs`) and
it buys two things: a field can be renamed on the wire without touching a use
case, and a use case can change shape without breaking clients. The cost is that
mapping file, and it is worth it the first time a breaking change has to be made
without breaking anything.

**Reads are projections, writes go through entities.** `IRoomRepository.ListAsync`
returns `RoomDto` because the query can build that shape in SQL and there is no
point loading an entity to copy it. `BookingService` builds a `Booking` entity
when it writes, because that is the thing the database stores.

**`Result<T>` instead of exceptions for expected failures.** "The slot is taken"
is not a bug, and it should not look like one in the logs. The use case returns a
result with a status, the API layer decides which HTTP status that means, and
nothing below the API layer knows HTTP exists.

**`TimeProvider` instead of `DateTime.UtcNow`.** The application layer asks the
clock for the time, so a test can supply a fixed one. `Program.cs` registers
`TimeProvider.System`; nothing else calls `DateTime` directly.

**CORS defaults to any origin.** The Angular client is served from a different
origin than the API, so the browser needs permission. With no configuration the
API allows any origin, which is fine for a public demo with no cookies and no
credentials. The moment authentication with cookies is added, this has to become
an explicit list: set `Cors__AllowedOrigins` (comma separated) in the environment
and the code switches to `WithOrigins`.

**The client reads its API address at run time.** `web/scripts/write-config.mjs`
writes `public/config.js` before the build, from `API_BASE_URL`. One build of the
client can therefore point at testing, staging or production without being
rebuilt by hand, and the same script writes `version.json` from
`RENDER_GIT_COMMIT` so a deployment can be verified the same way the API is.

**SQLite with `EnsureCreated`, not migrations.** The point of this repository is
that `dotnet run` works on a clean machine with nothing installed. Migrations
would be the right call for a service that keeps its data; they would also mean
committing the first migration and running `dotnet ef` to change anything. It is
a deliberate trade, and the first thing to change before this holds real data.

**Validation is explicit.** The commands have nullable strings, and two small
static classes check them. No attribute scanning, no filter pipeline: the rules
are in one file you can read in a minute, and the error keys line up with the
JSON field names. Room existence is checked in the use case because it needs the
database, and it comes back as a validation error on `roomId` rather than a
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

## The branch model

Three branches, three environments, one direction:

| Branch | What lands there | Environment it deploys |
| --- | --- | --- |
| `develop` | merged work, the first stop for every feature | testing |
| `main` | work that has already run in testing | staging |
| tag `v*` on `main` | a release you decided to ship | production, after approval |

A pull request is built and tested wherever it is opened, and deploys nothing.
Merging is the only thing that moves code between environments: `develop` into
`main` is the promotion from testing to staging, and a tag is the promotion from
staging to production.

### Why a testing environment exists

Testing answers one question before staging has to hold the code: does the merged
branch work as a deployment? It is the first place the code runs in the shape it
will ship in, with the same Dockerfile, the same static build, the same deploy
hook and the same `/version` check, at a URL you can click. Staging then stays a
rehearsal of production instead of a queue of merges nobody has looked at.

What belongs in testing: the latest `develop` running the whole product, an empty
database, and the smoke checks after each deploy (create a room, book a slot, try
the clash). What does not: anything whose data has to survive, a second copy of
production's configuration, or a demo you would show someone. It is disposable by
design, and its SQLite file is wiped on every deploy like every free Render
service.

## The pipeline

`.github/workflows/pipeline.yml` runs on every pull request, every push to
`develop` and `main`, every `v*` tag, and on demand:

| Trigger | Build and test | Deploy testing | Deploy staging | Deploy production |
| --- | --- | --- | --- | --- |
| Pull request | yes | no | no | no |
| Push to `develop` | yes | yes, once deploys are on | no | no |
| Push to `main` | yes | no | yes, once deploys are on | no |
| Tag `v*` | yes | no | no | yes, after approval, if the commit is on `main` |
| Manual run | yes | no | no | only when the run is on `main`, after approval |

Build and test restores, builds the whole solution with `-warnaserror`, runs both
test suites, keeps the `.trx` results and the published API as artifacts, then
installs Node, runs the client tests and builds the Angular client.

Each of the three deploy jobs does the same four things: trigger the API deploy
hook, trigger the client deploy hook, then wait until `https://.../version`
reports the commit that was just pushed, and until `https://.../version.json`
reports the same commit on the client. That last part is the difference between
"the pipeline said it deployed" and "the thing serving traffic is the code I
merged", and it is the same check in testing, staging and production.

Production is a GitHub environment with required reviewers, so the job stops and
waits for a person. Before that, a guard job (`guard-production-ref`) proves the
commit is on `main`: a manual run started from `develop` or from a feature
branch skips production and writes the reason to the run summary, so picking the
wrong branch by hand cannot ship a testing build. `.github/workflows/rollback.yml`
is manual: pick `testing`, `staging` or `production`, paste a full commit SHA,
and it redeploys both services of that environment from that commit and verifies
them. Production still waits for approval, and its rollback takes only a commit
that is on `main` (the same guard).

**Deploys are switched off until you configure them.** Both workflows check the
repository variable `RENDER_DEPLOY_ENABLED`. While it is unset, the deploy jobs
are skipped and a push still builds and tests green, instead of failing on a
missing secret. To turn deploys on:

1. Apply `render.yaml` as a Blueprint in Render. It creates six services:
   `roombooking-api-testing`, `roombooking-web-testing`,
   `roombooking-api-staging`, `roombooking-web-staging`,
   `roombooking-api-production`, `roombooking-web-production`.
2. Add six repository secrets with the six deploy hook URLs:
   `RENDER_TESTING_API_HOOK`, `RENDER_TESTING_WEB_HOOK`,
   `RENDER_STAGING_API_HOOK`, `RENDER_STAGING_WEB_HOOK`,
   `RENDER_PROD_API_HOOK`, `RENDER_PROD_WEB_HOOK`.
3. Set the repository variable `RENDER_DEPLOY_ENABLED` to `true`.
4. Add required reviewers to the `production` environment under Settings,
   Environments. `testing` and `staging` need no protection rules.

The six hostnames in the `env:` block at the top of each workflow
(`roombooking-api-testing` and friends) come from the service names in
`render.yaml`. The deploy, rollback and verify steps read them from there, so a
rename is one line per workflow.

Why deploy hooks and not Render's own auto-deploy? Because then there would be two
paths into every environment: a push would deploy through Render directly, and
the pipeline would deploy again. With auto-deploy off, the pipeline is the only
way in, it can be gated on tests, and it can verify the result.

## Deploying to Render

The free tier is enough for this project, with three limits worth knowing:

- A free web service spins down after 15 minutes without traffic and takes about
  a minute to wake up. The first request after a quiet period is slow, and the
  pipeline allows for it.
- The filesystem is ephemeral. The SQLite file is lost on every deploy, restart
  or wake-up, so the demo starts empty again. Real data needs a managed database.
- Each workspace gets 750 free instance hours a month, shared by all its free web
  services. Three API services running all month would use about 2190, but they
  spin down when idle, so in practice this is fine. If Render suspends your free
  services near the end of a month, that is why.

The Arabic guide (`RENDER-GUIDE-AR.md`) walks through the dashboard click by
click, with what each screen is for.

## Layout

```
src/RoomBooking.Domain/          Room, Booking
src/RoomBooking.Application/
  Abstractions/                  repository and probe interfaces
  Bookings/                      BookingService, validation, command, DTO, query
  Rooms/                         RoomService, validation, command, DTO
  Common/Result.cs               the use case outcome
  DependencyInjection.cs         AddApplication()
src/RoomBooking.Infrastructure/
  Persistence/                   BookingDbContext, repositories, DatabaseProbe
  DependencyInjection.cs         AddInfrastructure(), InitializeDatabaseAsync()
src/RoomBooking.Api/
  Contracts/                     the wire format
  Endpoints/                     rooms, bookings, health and version
  Http/ApiMapping.cs             result -> status code, DTO -> contract
  Program.cs                     composition root, CORS, startup
tests/RoomBooking.Api.Tests/     the 24 HTTP tests (unchanged from the first version)
tests/RoomBooking.Application.Tests/  the 8 use-case tests with fakes
web/                             Angular 22 client
  src/app/api/                   one method per endpoint
  src/app/config.ts              reads config.js
  scripts/write-config.mjs       writes config.js and version.json before a build
  public/config.js               where the API is, for local development
render.yaml                      the six Render services
.github/workflows/               pipeline and rollback
Directory.Build.props            warnings are errors, analyzers on, for every project
.editorconfig                    formatting and per-rule severities, shared with the IDE
Dockerfile                       two-stage build, API only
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
- Add authentication and an owner on each booking, so cancelling is authorized,
  and switch CORS to an explicit origin list at the same time.
- Add paging to `/bookings` before the table grows.
- Add component tests that drive the real templates against a mocked HTTP backend,
  once the UI stops changing.
