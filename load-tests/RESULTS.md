# Redirect load test results

All runs were done on 29 and 31 December 2026 with k6, against a local backend.
The app and the load generator ran on the same machine, so treat the figures as
relative comparisons, not production capacity. Scripts: `load-tests/scripts`.

- **Build:** Release
- **Database:** PostgreSQL
- **Click queue (sections 3–6):** in-memory, 10,000 slots, drops clicks when full

## Summary at 100 VUs (60s)

| Stage | req/s | p95 (ms) | Failed requests | Clicks saved |
|---|---|---|---|---|
| Insert in request, before pool fix | 1,225 | 161.29 | 29 | not counted |
| Insert in request, after pool fix | 5,920 | 25.75 | 0 | each successful redirect |
| Queue, batch 500 (timed run) | 7,852 | 21.86 | not recorded | 69% |

The queue made redirects faster but no longer saves every click. The single
consumer wrote about 5,800–6,000 rows/s, close to the request rate of the
insert-in-request version.

## 1. Click insert inside the request, before the pool fix

100 VUs, 60s.

| Requests | req/s | min | med | avg | p90 | p95 | max | Failed |
|---|---|---|---|---|---|---|---|---|
| 73,736 | 1,224.82 | 998.9 µs | 28.89 ms | 80.81 ms | 83.00 ms | 161.29 ms | 5.08 s | 29 (0.03%) |

The failures were PostgreSQL `53300: sorry, too many clients already` errors.

## 2. After the pool fix

Npgsql `Maximum Pool Size=80`, `Connection Idle Lifetime=60`.
60s per level.

| VUs | Requests | req/s | min | med | avg | p90 (ms) | p95 (ms) | max (ms) | Failed |
|---|---|---|---|---|---|---|---|---|---|
| 10 | 303,268 | 5,054.25 | 0 s | 1.64 ms | 1.92 ms | 2.58 | 3.14 | 130.95 | 0 |
| 50 | 353,007 | 5,882.50 | 1.11 ms | 7.62 ms | 8.38 ms | 11.68 | 13.32 | 834.09 | 0 |
| 100 | 355,246 | 5,920.11 | 3.22 ms | 15.56 ms | 16.76 ms | 22.58 | 25.75 | 669.14 | 0 |
| 200 | 388,789 | 6,477.04 | 1.52 ms | 29.12 ms | 30.68 ms | 39.30 | 43.30 | 165.66 | 0 |

An earlier 100 VU run with the same fix: 333,874 requests, 5,563.50 req/s,
p95 27.81 ms, max 943.98 ms, no failures.

## 3. Queue with single-row inserts (short run)

| k6 checks | Rows saved | Clicks dropped |
|---|---|---|
| 55,103 | 15,430 | at least 39,001 (last warning logged) |

Most clicks were dropped, so no full run was done. Next step: batching.

## 4. Queue with batch size 500

### Warm-up (10 VUs, 15s)

42,015 redirects, 42,015 rows saved, no drop warnings.

### Full run (60s per level)

| VUs | Requests | req/s | avg (ms) | p95 (ms) | Failures |
|---|---|---|---|---|---|
| 10 | 387,538 | 6,459.1 | 1.46 | 2.95 | 0 |
| 50 | 463,343 | 7,721.7 | 6.36 | 11.88 | 0 |
| 100 | 518,563 | 8,642.1 | 11.44 | 19.41 | 0 |
| 200 | 509,314 | 8,486.3 | 23.39 | 38.06 | 0 |

1,310,590 rows saved across the whole run out of 1,878,758 redirects, so
roughly 30% of clicks were not saved.

## 5. Queue with batch size 1000

Full run, 60s per level.

| VUs | Requests | req/s | med (ms) | avg (ms) | p90 (ms) | p95 (ms) | max (ms) | Failed |
|---|---|---|---|---|---|---|---|---|
| 10 | 419,049 | 6,983.98 | 1.11 | 1.34 | 1.92 | 2.58 | 160.65 | 0 |
| 50 | 456,848 | 7,612.11 | 5.36 | 6.44 | 8.99 | 12.40 | 1,020 | 0 |
| 100 | 482,235 | 8,036.62 | 10.74 | 12.32 | 17.35 | 21.74 | 774.38 | 0 |
| 200 | 492,407 | 8,204.97 | 21.60 | 24.19 | 35.16 | 41.97 | 656.61 | 0 |

Saved row counts are not recorded here for this run. Compared with the batch 500
full run, req/s differs by less than 9% at every level (+8.1% at 10 VUs, -1.4%
at 50, -7.0% at 100, and -3.3% at 200). With one run each, this shows no clear
difference.

## 6. Batch size comparison at 100 VUs

These are separate runs from the full runs in sections 4 and 5.

| Batch size | Redirects | Rows saved | Not saved | Save time per batch | Rows/s |
|---|---|---|---|---|---|
| 500 | 471,178 | 326,023 (69%) | 145,155 | about 84–86 ms | about 5,800–6,000 |
| 1000 | 464,064 | 370,388 (80%) | 93,676 | about 152–162 ms | about 6,200–6,600 |

The batch 500 run here did 7,852 req/s with p95 21.86 ms, with batch timing
logs added. Each batch size has one timed run.

## Open problem

At 100 VUs, clicks arrive faster than one consumer saves them. The queue fills
and the excess is dropped. Doubling the batch size helped but did not close the
gap. Next experiment: more than one consumer.