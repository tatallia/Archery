# Archery - Architecture and Business Logic

Last updated: December 16, 2026.

## Contents

1. [Purpose and Scope](#1-purpose-and-scope)
2. [Terminology and Data Model](#2-terminology-and-data-model)
3. [Project Architecture](#3-project-architecture)
4. [Business Processes and Rules](#4-business-processes-and-rules)
5. [Scoring with Ratings](#5-scoring-with-ratings)
6. [Statistics in Detail](#6-statistics-in-detail)
7. [API and Integration Examples](#7-api-and-integration-examples)
8. [Data Integrity and Deletion Behavior](#8-data-integrity-and-deletion-behavior)
9. [Development Environment and Database](#9-development-environment-and-database)
10. [Tests and Quality Assurance](#10-tests-and-quality-assurance)
11. [Guide for New Developers](#11-guide-for-new-developers)
12. [Key Code Entry Points](#12-key-code-entry-points)

## 1. Purpose and Scope

Archery is an application for managing archery events on animal target courses and their results. It manages:

- Courses with a name, location, postal code, and number of animals/targets.
- Players with names, a nickname, and an optional email address.
- Events with a date, name, and assigned course.
- Player registrations for events.
- One score per registration and animal number.
- Shared ratings that define points and the required arrow number.
- Event statistics, leaderboards, and player statistics across multiple events.

The application exposes these features through an HTTP API. `Archery.Web.App` contains the implemented user interface. The statistics views described below are data provided by the backend and displayed by the user interface.

A typical workflow is to create an event with a course and players, record results, and then retrieve statistics. Results can be saved individually or in a batch for an event.

```mermaid
flowchart TD
	A["Create an event with a course and players"] --> B["Provide registrations and registration IDs"]
	B --> C{"Record results"}
	C -->|Individually| D["Record a score for one registration and animal"]
	C -->|In a batch| E["Record multiple scores for an event"]
	D --> F["Validate input and map points to a rating"]
	E --> F
	F --> G["Save scores with registration, animal number, and rating"]
	G --> H["Retrieve statistics calculated from saved scores"]
	H --> I["Event: points, leaderboard, and recording progress"]
	H --> J["Player: overall performance and event history"]
	H -->|Record more results| C
```

## 2. Terminology and Data Model

### 2.1 Terminology

| Term | Meaning |
|---|---|
| ArcheryTrail | A course with a defined number of animals/targets. |
| AnimalNumber | The number of an animal/target on the course; not the arrow number. |
| Player | A player master record that can be used in multiple events. |
| Event | An event with a name, date, and exactly one course. |
| PlayerEvent | A specific player's registration for an event. |
| Score | A saved result for a registration at a particular animal. |
| Rating | A shared scoring value consisting of points and an arrow number. |
| ScoredRound | In statistics, one saved score for an animal and a registration; not an entire event or a single arrow. |
| CumulativePoints | A player's running total of points within an event. |

**Important:** `PlayerId`, `EventId`, `PlayerEventId`, and `Score.Id` are different identities. Saving a score requires `PlayerEventId`, not just `PlayerId`.

### 2.2 Tables and Relationships

```text
ArcheryTrail (1) ---- (n) Event
							|
						   (1)
							|
						   (n)
Player (1) --------- (n) PlayerEvent (1) ---- (n) Score (n) ---- (1) Rating
```

| Table | Key Columns | Meaning |
|---|---|---|
| `archery_trail` | `id`, `name`, `location`, `postal_code`, `animal_count` | Course master data. |
| `player` | `id`, `first_name`, `last_name`, `nick_name`, `email` | Player master data. |
| `event` | `id`, `name`, `date`, `archery_trail_id` | Event and its assigned course. |
| `player_event` | `id`, `player_id`, `event_id` | Link between a player and an event. |
| `rating` | `id`, `arrow_number`, `points` | Scoring catalog. |
| `score` | `id`, `animal_number`, `player_event_id`, `rating_id` | Result referencing a registration and a rating. |

All entities have an integer primary key named `Id`. EF uses entity names as table names through its conventions, and the NamingConventions extension supplies `snake_case` names.

There is currently no separate Animal entity, no shot log containing every individual arrow, and no historical snapshot model for master data.

### 2.3 Database Rules

- Player nicknames are unique.
- Non-null email addresses are unique; email is optional.
- The combination of `PlayerId` and `EventId` is unique: a player can register for the same event only once.
- The combination of `PlayerEventId` and `AnimalNumber` is unique: one result per animal and registration.
- The combination of `Rating.ArrowNumber` and `Rating.Points` is unique.
- The `CK_Rating_Points_ArrowNumber` CHECK constraint allows only the combinations listed in Chapter 5.
- Scores must reference existing registrations and ratings.

The EF entities limit names and field lengths: player first name, last name, and nickname to 45 characters, email to 128; course name and location to 45, postal code to 5; event name to 100. These entity constraints are not consistently reflected by equivalent API validation attributes in the request models.

## 3. Project Architecture

### 3.1 Layers and Responsibilities

| Project | Responsibility |
|---|---|
| `Archery.Web.API` | ASP.NET Core host, controllers, routing, HTTP responses, request validation, and dependency injection. |
| `Archery.Domain.Contract` | Service interfaces such as `IScoreService` and `IStatisticsService`. |
| `Archery.Domain.Logic` | Service implementations; currently mostly forwarding calls to repository interfaces. |
| `Archery.Domain.Model` | Domain input/output models, statistics models, and a shared ID interface; no EF entities. |
| `Archery.Data.Contract` | Repository interfaces describing data access using domain models. |
| `Archery.Data.Repository` | EF queries, entity-to-domain mapping, business validation, transactions, and statistics calculations. |
| `Archery.Data.EF` | `ArcheryContext`, entities, relationships, indexes, constraints, rating seeds, migrations, and SQL test data. |
| `Archery.Data.Repository.Test` | xUnit integration tests against a real MySQL/MariaDB database. |
| `Archery.Web.App` | Placeholder for a future user interface; not part of the current .NET solution. |

The solution is `Archery.slnx`. All .NET projects currently target `net10.0`. Database integration uses EF Core 9.0.23, Pomelo 9.0.0, EFCore.NamingConventions 9.0.0, and MySqlConnector 2.6.1. These package versions do not automatically match the .NET version.

### 3.2 Request Flow

```text
HTTP/JSON request
	-> Controller
	-> Service interface / Service
	-> Repository interface / Repository
	-> ArcheryContext
	-> MySQL or MariaDB

Response: Entity data -> Domain model -> HTTP/JSON response
```

Example: `GET /api/statistics/event/1` goes from `StatisticsController` through `StatisticsService` to `StatisticsRepository`. The repository loads the event with its course, registrations, players, scores, and ratings, and calculates an `EventStatistics` model.

Most current business logic resides in repositories, not services. New developers should not infer the actual location of a rule solely from the `Domain.Logic` project name.

### 3.3 Dependencies

- Domain models are the shared data contracts.
- Domain and data contracts reference domain models.
- Domain services use data contracts, not concrete EF repositories.
- Repositories use data contracts, domain models, and Data.EF.
- Data.EF currently references Data.Contract and thereby also accesses shared domain types.
- The API host knows the concrete implementation layers for registration.

`AddRepositories()` and `AddServices()` register all six functional areas: courses, events, registrations, players, scores, and statistics. Services and repositories are `Scoped`; the DbContext is also registered through `AddDbContext`. A DbContext must not be used as a shared singleton or concurrently for multiple database operations.

### 3.4 Model Conventions

- `*Addable`: Input model for creation without a generated ID.
- `*Changeable`: Model with an ID for updates or simple responses.
- `EventFull`: Event details including the course and players with registration IDs.
- `EventPlayer`: Player information plus `PlayerEventId`.
- Statistics models are calculated read models, not stored tables.

Read queries mostly use `AsNoTracking()`. Write operations load and modify tracked entities and save them using `SaveChangesAsync`. Controllers, services, and repositories propagate `CancellationToken`.

## 4. Business Processes and Rules

### 4.1 Course Management

Courses can be created, read, updated, and deleted. A course used by an event cannot be deleted.

`AnimalCount` determines the planned rounds for an event and the upper animal-number limit for batch imports. Changing the animal count can therefore affect statistics for existing events. There is currently no versioning or automatic check that existing scores still match the course after such a change.

### 4.2 Player Management

Players can be managed separately through the player API. On creation and update, the repository checks for duplicate nicknames and non-null email addresses; unique database indexes provide additional protection.

**Current behavior:** Players are physically deleted. Their registrations and scores are removed by cascading deletion.

**Known limitation:** The update duplicate check currently does not exclude the player's own ID. An update with an unchanged nickname or email can therefore be rejected as a duplicate. This is an implementation limitation, not an intended business rule.

### 4.3 Creating an Event

`POST /api/events` expects an event name, date, an embedded new course, and at least one embedded new player.

The repository:

1. Checks that a course is supplied and at least one player is specified.
2. Begins an explicit database transaction.
3. Creates a new course.
4. Creates new players.
5. Creates the event and the corresponding `PlayerEvent` registrations.
6. Commits the transaction only after all save operations succeed.

An error should not leave a partially created event behind. Duplicate player nicknames/emails are treated as conflicts.

**Important for integrations:** This event-creation operation does not accept existing course or player IDs. A course created separately is not automatically reused here. Existing players can subsequently be assigned to an existing event through the registration API. Creating an event directly from existing master data is currently not a separate API use case.

The simple event response and event list contain `Id`, `Name`, and `Date`. `GET /api/events/{id}` additionally returns the course and players with registration IDs. Updating an event changes only its name and date, not its course or participant list.

### 4.4 Managing Registrations

A registration references an existing player and an existing event. Duplicate registrations of the same player for the same event are rejected. On update, the registration itself is excluded from the duplicate check.

The registration API can also reassign a registration to a different player or event. Existing scores remain attached to the same `PlayerEventId`, so their statistical assignment changes accordingly. There is no additional validation of existing results against the new course in this operation.

### 4.5 Recording and Correcting Individual Scores

A score request contains `PlayerEventId`, `AnimalNumber`, and `Points`. The repository:

- checks that the registration exists;
- resolves the point value to an existing rating;
- checks whether another score already exists for the registration and animal number;
- stores `RatingId` instead of points in the score table.

On update, the score to modify is located first, and its own score ID is excluded from the duplicate check. An update can change the animal number, registration, and rating reference. It does not modify the shared rating record.

**Validation limitation:** The individual-score operation currently checks neither positive animal numbers nor the `AnimalCount` upper limit in the repository. These rules exist in the batch path. API routes validate positive IDs, but not automatically the animal number in the score body.

### 4.6 Recording Scores in a Batch for an Event

`POST /api/scores/event/{eventId}` processes results grouped by registration. It is an insert, not an upsert or a replacement of all event results.

Validation checks:

- at least one registration group;
- at least one score per group;
- positive registration IDs and positive animal numbers;
- point values for which a rating exists;
- no duplicate registration/animal-number pairs in the request;
- existence of the event;
- animal numbers no greater than the event course's `AnimalCount`;
- existence of all registrations and their assignment to this specific event;
- no conflicts with already saved scores.

The scores are saved together in one `SaveChangesAsync` call. With transactional database support, saving such a batch is atomic: if an insert fails, only part of the batch must not remain saved. A unique-constraint error with database code 1062 is translated into a conflict. Other database errors are not indiscriminately hidden as business success or conflicts.

Partial recording is allowed: a batch does not have to include all animals and participants. This is the basis for tracking recording progress.

## 5. Scoring with Ratings

### 5.1 Current Scoring Catalog

| RatingId | Points | ArrowNumber |
|---:|---:|---:|
| 1 | 20 | 1 |
| 2 | 18 | 1 |
| 3 | 16 | 1 |
| 4 | 14 | 2 |
| 5 | 12 | 2 |
| 6 | 10 | 2 |
| 7 | 8 | 3 |
| 8 | 6 | 3 |
| 9 | 4 | 3 |
| 10 | 0 | 3 |

`ArrowNumber` identifies the arrow with which the result was achieved and is interpreted as the number of arrows required up to that point. A result of 12 points therefore means two arrows. In the current model, a value of 0 represents a miss after three arrows.

The specific hit zones represented by the three point values per arrow are not defined as separate entities or rules. Separate results for all previously shot arrows are not stored either.

### 5.2 Why Ratings Are Shared

Many scores have the same scoring value. Instead of repeating points and the arrow number for every score, each score references a shared rating record. The API retains `Points` in its input and output format, making the internal normalization transparent to API consumers.

Ratings are supplied through EF `HasData` and the migration; the SQL test-data script recreates the same catalog after emptying the tables. There is currently no rating controller or business API for editing the scoring catalog.

Rating IDs are references, not point values. An ID of 3 means 16 points, not 3 points. New integrations should use the API point values and must not confuse internal IDs with points.

### 5.3 Effects of Rating Changes

Ratings are shared by many scores. Directly changing their points or arrow number therefore retroactively affects all statistics based on them. A rating referenced by scores cannot be deleted because of `Restrict`.

A different scoring system requires coordinated changes to seeds, the CHECK constraint, migrations, test data, tests, and API/statistics semantics. If different scoring systems are to apply in parallel or historically, an explicit versioning model is required; this is currently not implemented.

## 6. Statistics in Detail

### 6.1 Shared Calculation Principles

Statistics are recalculated in `StatisticsRepository` on every request. There are no stored totals, statistics caches, or precomputed leaderboards.

- Only existing scores are considered.
- A missing score means "not recorded yet," not 0 points.
- An existing score with 0 points is a recorded round and counts as three arrows.
- Percentages use a scale from 0 to 100, not 0 to 1.
- Division returns `decimal?`. A denominator of 0 produces `null`.
- No fixed business rounding, such as rounding to two decimal places, is applied.
- Changes and deletions affecting scores or relationships take effect on the next request.

The user interface should display `null` as something like "No data yet" or "-". It must not be indiscriminately equated with the semantically different value 0.

### 6.2 Overall Event Statistics

Endpoint: `GET /api/statistics/event/{eventId}`. Response model: `EventStatistics`.

| Field | Meaning / Calculation |
|---|---|
| `EventId`, `EventName` | Event identity and name. |
| `AnimalCount` | Current animal count of the assigned course. |
| `TotalPoints` | Sum of all rating points for all event scores. |
| `ArrowCount` | Sum of all rating arrow numbers for all event scores. |
| `ScoredRounds` | Number of all saved scores in the event. |
| `TotalRounds` | `AnimalCount * number of registrations`. |
| `AveragePointsPerArrow` | `TotalPoints / ArrowCount`; `null` when there are no arrows. |
| `FirstArrowHitPercentage` | `100 * number of scores with ArrowNumber == 1 / ScoredRounds`; `null` when there are no scores. |
| `ProgressPercentage` | `100 * ScoredRounds / TotalRounds`; `null` when there are no planned rounds. |
| `LeaderPlayerIds` | IDs of all leading players with at least one score. |
| `Players` | Statistics for all registered participants, including those without scores. |

The progress indicator describes **result-recording progress**, not the physical location of players on the course. It is neither a schedule nor live tracking.

All registrations contribute to `TotalRounds`, regardless of whether those players already have results. Late registrations can reduce the progress percentage. The implementation does not artificially cap percentages at 100; invalid animal numbers from other write paths or later course changes can therefore cause inconsistent progress values.

### 6.3 Leaderboard and Leaders

`Players` is sorted by total points descending, then by `PlayerId` ascending for equal points. Sorting by ID provides a stable technical order, not a sporting tie-breaker.

Only players with at least one score are considered for `LeaderPlayerIds`. All players with the highest total points are returned as leaders. There is no additional tie-breaker based on arrow count, hit percentage, or the number of completed rounds.

A player with a recorded zero-point score can lead when no other scores exist. If there are no scores at all, `LeaderPlayerIds` remains empty; not all participants are returned as winners.

The leaderboard compares total points achieved so far. If results have been recorded to different degrees of completion, the ranking is provisional and is not normalized by the number of rounds.

### 6.4 Per-Player Statistics Within an Event

An entry in `EventStatistics.Players` is an `EventPlayerStatistics`:

| Field | Meaning / Calculation |
|---|---|
| `PlayerId` | Player ID. |
| `PlayerEventId` | Registration ID for this event. |
| `NickName` | Current nickname. |
| `TotalPoints` | Sum of points for the registration. |
| `ScoredRounds` | Number of recorded scores for this registration. |
| `ArrowCount` | Sum of the arrow numbers for these scores. |
| `AveragePointsPerRound` | `TotalPoints / ScoredRounds`; `null` when there are no scores. |
| `FirstArrowHitPercentage` | Percentage of recorded scores achieved with the first arrow. |
| `ScoreProgress` | Individual values and running point totals sorted by animal number. |

A player without scores remains in the list: points, rounds, and arrows are 0, the average and hit percentage are `null`, and the progress list is empty.

### 6.5 ScoreProgressPoint and CumulativePoints

`ScoreProgressPoint` is not a stored score but a calculated data point for result progression:

- `AnimalNumber`: Animal number.
- `Points`: Points at this animal.
- `CumulativePoints`: Sum of all recorded points for this registration up to and including this animal, sorted by animal number.

Example with animal number 3 not yet recorded:

| AnimalNumber | Points | CumulativePoints |
|---:|---:|---:|
| 1 | 20 | 20 |
| 2 | 10 | 30 |
| 4 | 0 | 30 |
| 5 | 16 | 46 |

No artificial zero-value data point is generated for animal 3. Progression is sorted by animal number, not by the date the result was saved. The final `CumulativePoints` value equals the registration's total points. Correcting an earlier animal changes all subsequent cumulative values.

Possible visualization: animal number on the X-axis and `CumulativePoints` on the Y-axis; `Points` can additionally be displayed as an individual value.

### 6.6 Overall Player Statistics Across Multiple Events

Endpoint: `GET /api/statistics/player/{playerId}`. Response model: `PlayerStatistics`.

| Field | Meaning / Calculation |
|---|---|
| `PlayerId`, `NickName` | Player identity and current nickname. |
| `PlayedEvents` | Number of registrations with at least one score. |
| `TotalPoints` | Sum of all points across all of this player's registrations. |
| `ScoredRounds` | Number of all recorded scores for this player. |
| `AveragePointsPerRound` | Total points divided by all recorded rounds. |
| `FirstArrowHitPercentage` | Percentage of this player's recorded scores achieved with the first arrow. |
| `Events` | Event history of all registrations, including those without scores. |

`PlayedEvents` does not mean "fully completed." A single score is sufficient. A registration without results appears in `Events` but does not increase `PlayedEvents`.

Overall averages are calculated from all scores, not as the unweighted average of individual event averages. Events with more recorded rounds therefore carry proportionally more weight.

### 6.7 Player Event History Entry

A `PlayerEventStatistics` contains:

- `EventId`, `PlayerEventId`, `EventName`, `Date`.
- `ArcheryTrailId`, `ArcheryTrailName`, `ArcheryTrailLocation`.
- `TotalPoints`, `ScoredRounds`, `AveragePointsPerRound`, and `FirstArrowHitPercentage` for this registration.

History is sorted by event date ascending, then by event ID ascending: older events first. It currently includes neither a rank nor `ScoreProgress`, `ArrowCount`, or a separate progress percentage for each history entry.

### 6.8 Calculation Examples

**One player in one event:** Scores of 20, 10, and 0 points result in:

- Total points: `20 + 10 + 0 = 30`.
- Recorded rounds: 3.
- Arrows: `1 + 2 + 3 = 6`.
- Points per round: `30 / 3 = 10`.
- First-arrow hit percentage: `100 * 1 / 3 = 33.333... %`.
- Cumulative points: 20, 30, 30.

**Event with five participants and 30 animals:** If the five scores recorded so far are 20, 10, 0, 16, and 8:

- `TotalRounds = 5 * 30 = 150`.
- `ScoredRounds = 5`.
- `TotalPoints = 54`.
- `ArrowCount = 1 + 2 + 3 + 1 + 3 = 10`.
- `AveragePointsPerArrow = 54 / 10 = 5.4`.
- `FirstArrowHitPercentage = 100 * 2 / 5 = 40 %`.
- `ProgressPercentage = 100 * 5 / 150 = 3.333... %`.

**Weighted player average:** One event with 30 points in three rounds and another with 32 points in two rounds result in `62 / 5 = 12.4` points per round. The simple average of 10 and 16 would be 13 and does not match the implemented overall calculation.

### 6.9 Missing Data and Effects of Changes

| Situation | Behavior |
|---|---|
| Event or player does not exist | Statistics endpoint returns HTTP 404. |
| Event has participants but no scores | Points/arrows/rounds = 0, no leaders, averages and first-arrow hit percentage = `null`; progress = 0 when `TotalRounds` is positive. |
| Event has no participants | Empty participant list, `TotalRounds = 0`, progress and averages = `null`. |
| Player has no registrations | Empty history, `PlayedEvents = 0`, points/rounds = 0, average and hit percentage = `null`. |
| Registration without scores | History entry exists but does not count as played. |
| Recorded score with 0 points | Counts as a round, three arrows, no first-arrow result. |
| Score is corrected/deleted | Totals, percentages, leaderboard, and progression are recalculated on the next request. |
| Master data changes | Current names, course data, and event data also appear in historical reports. |

## 7. API and Integration Examples

### 7.1 Endpoints

All routes use the `/api` prefix. The following examples use the usual lowercase form of controller routes.

| Area | Methods and Paths |
|---|---|
| Courses | `GET /api/archerytrails`, `POST /api/archerytrails`; `GET`, `PUT`, `DELETE /api/archerytrails/{id}`. |
| Players | `GET /api/players`, `POST /api/players`; `GET`, `PUT`, `DELETE /api/players/{id}`. |
| Events | `GET /api/events`, `POST /api/events`; `GET`, `PUT`, `DELETE /api/events/{id}`. |
| Registrations | `GET /api/playerevents`, `POST /api/playerevents`; `GET`, `PUT`, `DELETE /api/playerevents/{id}`. |
| Individual score | `POST /api/scores`; `GET`, `PUT`, `DELETE /api/scores/{id}`. |
| Event scores | `GET /api/scores/event/{eventId}`. |
| Event/player scores | `GET /api/scores/event/{eventId}/player/{playerId}`. |
| Player scores | `GET /api/scores/player/{playerId}`. |
| Batch recording | `POST /api/scores/event/{eventId}`. |
| Event statistics | `GET /api/statistics/event/{eventId}`. |
| Player statistics | `GET /api/statistics/player/{playerId}`. |

There is currently no general `GET /api/scores` endpoint and no rating API. Lists are not paginated. Most lists have no explicitly guaranteed ordering; statistics ordering, however, is explicitly defined.

### 7.2 Example: Event with New Master Data

`POST /api/events`:

```json
{
  "name": "Spring Tournament",
  "date": "2027-04-10T10:00:00",
  "archeryTrail": {
	"name": "Forest Course",
	"location": "Linz",
	"postalCode": "4020",
	"animalCount": 30
  },
  "players": [
	{
	  "firstName": "Anna",
	  "lastName": "Example",
	  "nickName": "ForestArrow",
	  "email": null
	}
  ]
}
```

Player values must satisfy the uniqueness requirements of the existing master data; the ID of a subsequently created event or registration is not fixed in advance. Then retrieve `GET /api/events/{id}` to obtain the generated `playerEventId` values.

### 7.3 Example: Registering an Existing Player

`POST /api/playerevents`:

```json
{
  "eventId": 1,
  "playerId": 6
}
```

The response contains a separate `id` for the registration. This ID is used when saving scores.

### 7.4 Example: Individual Score

`POST /api/scores`:

```json
{
  "playerEventId": 1,
  "animalNumber": 1,
  "points": 20
}
```

The response is a `ScoreChangeable` with a generated `id` and the input fields. `ratingId` and `arrowNumber` are not part of the current score API model.

### 7.5 Example: Batch Recording

`POST /api/scores/event/1`:

```json
{
  "playerEvents": [
	{
	  "playerEventId": 1,
	  "scores": [
		{ "animalNumber": 1, "points": 20 },
		{ "animalNumber": 2, "points": 10 }
	  ]
	},
	{
	  "playerEventId": 2,
	  "scores": [
		{ "animalNumber": 1, "points": 16 }
	  ]
	}
  ]
}
```

This example assumes matching existing registrations and animal numbers without recorded results. Existing results cause a conflict and are not overwritten.

### 7.6 HTTP Behavior and Errors

- Successful reads: HTTP 200.
- Successful individual creations: HTTP 201 with `CreatedAtAction`, the resource, and a Location reference.
- Successful updates: HTTP 200 with the result.
- Successful deletions and batch recording: HTTP 204 with no response body.
- Missing individual resources: HTTP 404.
- Mismatched route/body ID on PUT: HTTP 400 with a validation response.
- Invalid batch format: HTTP 400.
- Business conflicts, such as a duplicate registration or score: HTTP 409 with a problem response, depending on the controller.
- Missing course when creating an event: explicitly handled as HTTP 412, provided the request reaches this repository check.

`[ApiController]` enables ASP.NET Core model validation. Positive route IDs are checked using `[Range(1, int.MaxValue)]`. This does not fully validate all body fields.

Score list queries return an empty list when no matching scores are found; this does not distinguish between a missing filter resource and one that simply has no results yet. Statistics and detail queries distinguish these cases with 404 instead.

Error responses are not fully standardized: some endpoints return text, others ProblemDetails or ValidationProblemDetails. Database errors that are not explicitly handled can result in server errors. API consumers should not rely on a single shared error JSON type.

## 8. Data Integrity and Deletion Behavior

| Deleted Resource | Effect in the Current Model |
|---|---|
| Score | Only this score is removed; the registration and rating remain. |
| PlayerEvent | The registration and all associated scores are removed. |
| Event | The event, registrations, and their scores are removed; players and the course remain. |
| Player | The player, all registrations, and their scores are removed. |
| ArcheryTrail | Deletion is prevented while events reference it. |
| Rating | Deletion is prevented while scores reference it; no public deletion API. |

**Important for customers:** Deleting players or events is not archiving or hiding them. Historical reports lose data as a result. Retention, deletion permissions, and any archiving/anonymization requirements must be clarified before customer deployment.

Database indexes are the final safeguard against concurrent requests. A preceding `AnyAsync` check alone does not prevent race conditions. Not all write paths translate subsequent database conflicts into the same HTTP response.

## 9. Development Environment and Database

### 9.1 Prerequisites

- .NET 10 SDK and a development environment supporting the `.slnx` format, such as Visual Studio.
- A reachable MySQL/MariaDB server compatible with the Pomelo provider.
- For CLI migrations, a version of the `dotnet ef` tool compatible with the EF Core version.
- A database account with the required permissions. In particular, integration tests require permissions to create and remove isolated test databases and make schema changes.

### 9.2 Configuration Locations

| Location | Purpose |
|---|---|
| `Archery.Web.API\appsettings.Development.json` | Development connection under `ConnectionStrings:ArcheryContext`. |
| `Archery.Web.API\appsettings.json` | General host/logging configuration; currently no general database connection. |
| `Archery.Data.EF\ArcheryContextFactory.cs` | Separate design-time connection for EF CLI commands. |
| `Archery.Data.Repository.Test\testsettings.json` | Connection for repository integration tests. |
| `Archery.Web.API\Properties\launchSettings.json` | Local launch profiles, URLs, and Development environment. |

The API, design-time factory, and tests use separate configuration paths. Changing the API connection does not automatically change the connection used by migration tools or tests.

For the API host, the connection can be supplied through the `ConnectionStrings__ArcheryContext` environment variable, for example. Secrets do not belong in version control. A production host requires separate credentials with limited permissions; local development defaults are not a secure production configuration.

`ServerVersion.AutoDetect` is used in runtime configuration, the factory, and the test setup. As a result, even startup or migration generation can fail if the database server is unreachable.

### 9.3 Local Workflow

From the repository root:

```powershell
dotnet restore Archery.slnx
dotnet build Archery.slnx
dotnet ef migrations list --project Archery.Data.EF\Archery.Data.EF.csproj
dotnet run --project Archery.Web.API\Archery.Web.API.csproj --launch-profile https
```

Database migrations must only be applied after checking the target connection and migration script; see the next section. The API does not automatically apply migrations or populate test data on startup.

The local profiles use `http://localhost:5104` and `https://localhost:7238`. The HTTPS profile may require a trusted local development certificate. In `Development`, Swagger UI is available at `/swagger`, and the OpenAPI document at `/openapi/v1.json`. The current host does not expose this API documentation outside the Development environment.

### 9.4 Migrations

Existing migrations:

- `20261209095218_Initial`.
- `20261216101728_NormalizeRating`.

The schema, migration history, and model snapshot must remain consistent.

### 9.5 SQL Test Data

`Archery.Data.EF\SQL\Testdata.sql` currently contains 10 courses, 7 players, 2 events, 9 registrations, 10 ratings, and 246 scores. It empties tables using `TRUNCATE` and temporarily disables foreign-key checks.

**This script is destructive and must never be run against customer or production databases without strict control.** It contains test/demo data, not production initialization or migrations.

## 10. Tests and Quality Assurance

### 10.1 Test Setup

`Archery.Data.Repository.Test` uses xUnit 2.9.3, Microsoft.NET.Test.Sdk, the Visual Studio test adapter, and coverlet.collector. Repository tests are marked `Category = Integration` and use a real database, not an in-memory substitute.

`RepositoryTestsBase` implements `IAsyncLifetime`. For every test instance:

1. The test connection is read.
2. A unique database name, `archery_repository_test_<GUID>`, is generated.
3. `USE archery;` in the test-data script is replaced with this isolated database.
4. The schema is created through EF migrations.
5. The SQL test-data script is executed.
6. After the test, the database is deleted and the context is disposed.

Isolation prevents tests from modifying each other's data. The cleanup logic and safe database-name replacement must not be bypassed.

### 10.2 Existing Test Areas

- `ArcheryTrailRepositoryTests`: Course CRUD and use by events.
- `PlayerRepositoryTests`: Player operations and duplicates.
- `EventRepositoryTests`: Event creation, master data/registrations, and event operations.
- `PlayerEventRepositoryTests`: Registrations and conflicts.
- `ScoreRepositoryTests` and `ScoreValidationTests`: Score CRUD, filters, and point validation.
- `EventScoresTests`: Batch recording, validation errors, and atomic persistence.
- `StatisticsRepositoryTests`: Totals, weighted averages, leaderboards, null cases, and arrow statistics.
- `RatingTests`: Rating catalog, constraints, foreign keys, and migration behavior.

These are primarily repository integration tests. They do not replace end-to-end HTTP/controller, user-interface, or load tests and do not guarantee that all current tests pass against every database state.

### 10.3 Execution

Use Test Explorer in Visual Studio or the CLI:

```powershell
dotnet test Archery.Data.Repository.Test\Archery.Data.Repository.Test.csproj
dotnet test Archery.Data.Repository.Test\Archery.Data.Repository.Test.csproj --filter "FullyQualifiedName~StatisticsRepositoryTests"
dotnet test Archery.Data.Repository.Test\Archery.Data.Repository.Test.csproj --filter "FullyQualifiedName~RatingTests"
```

For database connection errors, first check the server, port, credentials, and permissions. Many tests failing simultaneously may indicate a shared setup problem rather than many individual business errors.

MySQL and MariaDB use different error numbers for CHECK violations: MySQL 3819, MariaDB 4025. The rating test accepts both and also checks the specific constraint name. An arbitrary `DbUpdateException` alone does not prove that the intended rule was violated.

## 11. Guide for New Developers

### 11.1 Recommended Onboarding Order

1. Understand this document's terminology, IDs, and deletion behavior.
2. Read `Program.cs` and both DI registrations.
3. Trace a request from the controller through the service and repository to the DbContext.
4. Treat domain models and EF entities separately; an API field does not have to be persisted in the same form.
5. Compare entities and migrations, particularly for ratings.
6. Read the integration test setup and run a targeted repository test.
7. Read the two statistics models together with `StatisticsRepository`.
8. Only then extend an existing functional area.

### 11.2 Where Should Changes Be Made?

| Change | Affected Areas |
|---|---|
| New API use case | Controller, service interface/implementation, repository interface/implementation, and appropriate models. |
| New database field or relationship | EF entity/configuration, migration and snapshot, mapping, and, where applicable, the API model and test data. |
| New business validation | The affected repository write path; also check HTTP translation in the controller and tests. |
| New statistics metric | Statistics model, calculation in StatisticsRepository, contract/API impact, calculation tests, and documentation. |
| Different scoring system | Ratings, constraints, seeds, migrations, score resolution, statistics assumptions, and test data. |
| New repository or service | Also register it in `AddRepositories` or `AddServices`. |

### 11.3 Rules for Reliable Extensions

- Do not expose EF entities directly as API contracts; use existing domain models and projections.
- Structure production code around interfaces, even when private integration-test helpers use concrete repository types.
- Consider all write paths when introducing rules: individual creation, updates, batches, and indirect changes through relationships.
- Do not modify shared ratings when correcting a score.
- Do not replace foreign keys and unique indexes with prechecks alone.
- Propagate cancellation; do not synchronously block asynchronous database operations.
- Avoid tracking in read-only paths; explicitly load required navigation properties or project them in SQL.
- `!` on navigation properties is not runtime validation. It assumes existing foreign keys and correctly loaded navigation properties.
- Distinguish model, API, and database validation; in particular, C# `required` does not guarantee all business rules for strings, numbers, or dates.
- Test statistics against fixed expected numbers, including zero-point scores, missing scores, ties, and events of different sizes.
- Test migrations with existing data, not just empty schema creation.
- Use destructive SQL scripts only against isolated databases.
- Separate tests by their business subject and share only their setup.
- Declare test-data types using `TheoryData<...>` matching the theory parameters.
- Update this document for new features and intentional rule changes; do not derive documentation from older conversations when the code has since changed.

## 12. Key Code Entry Points

| Topic | File / Directory |
|---|---|
| Host and middleware | `Archery.Web.API\Program.cs` |
| HTTP endpoints | `Archery.Web.API\Controllers` |
| Service contracts | `Archery.Domain.Contract` |
| Repository contracts | `Archery.Data.Contract` |
| Input/output models | `Archery.Domain.Model` |
| Statistics fields | `Archery.Domain.Model\Statistics\EventStatistics.cs`, `PlayerStatistics.cs` |
| Statistics formulas | `Archery.Data.Repository\StatisticsRepository.cs` |
| Individual/batch score rules | `Archery.Data.Repository\ScoreRepository.cs` |
| Transactional event creation | `Archery.Data.Repository\EventRepository.cs` |
| Player duplicate checks | `Archery.Data.Repository\PlayerRepository.cs` |
| Registration validation | `Archery.Data.Repository\PlayerEventRepository.cs` |
| Database schema and relationships | `Archery.Data.EF\Entities`, `ArcheryContext.cs` |
| Scoring catalog | `Archery.Data.EF\Entities\Rating.cs` |
| Schema evolution | `Archery.Data.EF\Migrations` |
| Isolated test-data setup | `Archery.Data.Repository.Test\RepositoryTestsBase.cs` |
| Test/demo data | `Archery.Data.EF\SQL\Testdata.sql` |
