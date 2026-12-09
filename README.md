# Archery

## Statistics API

- `GET /api/statistics/event/{eventId}` returns participant totals, averages, cumulative score progress, leaders (including ties), event-wide arrow statistics and progress.
- `GET /api/statistics/player/{playerId}` returns a player's totals and event history, ordered chronologically for the performance chart. Each history entry includes event and trail details and statistics.

An unknown event or player returns 404. Registered participants without scores remain visible. `playedEvents` counts participations with at least one score; the history also includes registrations without scores. `scoredRounds` counts recorded scores, including zero-point rounds. Progress is recorded scores divided by participants times trail animal count. Only recorded animals appear in score progress; missing scores are not treated as misses. Averages and percentages are `null` when their denominator is zero. Percentages use a scale of 0–100; clients may round for display.

For arrow statistics, points 20/18/16 represent a first-arrow hit, 14/12/10 a second-arrow hit, 8/6/4 a third-arrow hit, and 0 three misses. First-arrow percentage is first-arrow hits divided by recorded rounds. Average points per arrow is total points divided by the derived number of arrows. The player average per round is weighted by recorded rounds across events. Event status is not included.