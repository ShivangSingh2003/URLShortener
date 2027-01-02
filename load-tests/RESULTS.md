# Redirect load test results

Runs were done on 29 and 31 December 2026 and 2 January 2027 with k6, against a
local backend. The app and the load generator ran on the same machine, so treat
the figures as relative comparisons, not production capacity. Scripts:
`load-tests/scripts`.

- **Build:** Release
- **Database:** PostgreSQL
- **Click queue (sections 3–8):** in-memory, 10,000 slots, drops clicks when full
- **Power:** battery power roughly halved throughput (section 8). The 2 January
  runs state the power source; it was not recorded for December.

## Summary at 100 VUs (60s)

| Stage | req/s | p95 (ms) | Failed requests | Clicks saved |
|---|---|---|---|---|
| Insert in request, before pool fix | 1,225 | 161.29 | 29 | not counted |
| Insert in request, after pool fix | 5,920 | 25.75 | 0 | each successful redirect |
| Queue, batch 500, 1 consumer (31 Dec, timed run) | 7,852 | 21.86 | not recorded | 69% |
| Queue, batch 500, 1 consumer (2 Jan, plugged in) | 9,927 | 16.85 | 0 | 71.5% (whole run) |
| Queue, batch 500, 2 consumers (2 Jan, plugged in) | 8,178 | 20.22 | 0 | 100% (whole run) |

With one consumer, clicks arrived faster than they were saved and the excess was
dropped. With two consumers, every click was saved, at the cost of some redirect
throughput.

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

## 7. One vs two consumers, plugged in (2 January)

Batch size 500, full run, 60s per level, Analytics table starting at 87 rows.

### 1 consumer

| VUs | Requests | req/s | med (ms) | avg (ms) | p90 (ms) | p95 (ms) | max (ms) | Failed |
|---|---|---|---|---|---|---|---|---|
| 10 | 468,316 | 7,805.09 | 1.07 | 1.20 | 1.76 | 2.43 | 196.53 | 0 |
| 50 | 593,469 | 9,890.68 | 4.28 | 4.96 | 6.93 | 9.01 | 870.52 | 0 |
| 100 | 595,721 | 9,927.33 | 8.82 | 9.95 | 14.08 | 16.85 | 661.07 | 0 |
| 200 | 592,824 | 9,878.60 | 18.08 | 20.09 | 28.08 | 33.35 | 460.75 | 0 |

### 2 consumers

| VUs | Requests | req/s | med (ms) | avg (ms) | p90 (ms) | p95 (ms) | max (ms) | Failed |
|---|---|---|---|---|---|---|---|---|
| 10 | 440,367 | 7,339.23 | 1.08 | 1.28 | 2.01 | 2.65 | 203.62 | 0 |
| 50 | 489,671 | 8,160.36 | 5.20 | 6.02 | 8.71 | 10.66 | 518.06 | 0 |
| 100 | 490,802 | 8,178.36 | 10.65 | 12.11 | 17.04 | 20.22 | 1,330 | 0 |
| 200 | 574,954 | 9,574.28 | 18.21 | 20.76 | 29.92 | 36.44 | 1,160 | 0 |

### Clicks saved (whole run)

| Consumers | Redirects | Rows saved | Not saved |
|---|---|---|---|
| 1 | 2,250,330 | 1,609,312 | 641,018 (28.5%) |
| 2 | 1,995,794 | 1,995,794 | 0 |

- With 2 consumers, req/s was lower at every level (-6.0% at 10 VUs, -17.5% at
  50, -17.6% at 100, -3.1% at 200). Each configuration has one run.
- Fewer redirects also means fewer clicks for the consumers to save, so "no
  drops" applies to this load on this machine.
- 1-consumer batch saves took about 70–80 ms early in the run and about 100 ms
  later (4,800–6,000 rows/s). Table growth is a possible cause, not yet tested.

## 8. Same comparison on battery power (2 January)

Same setup as section 7. **Do not use these as a baseline.** They are kept
because the two runs are comparable with each other.

### 1 consumer

| VUs | Requests | req/s | med (ms) | avg (ms) | p90 (ms) | p95 (ms) | max (ms) | Failed |
|---|---|---|---|---|---|---|---|---|
| 10 | 232,884 | 3,881.20 | 1.91 | 2.42 | 3.55 | 4.89 | 273.46 | 0 |
| 50 | 286,223 | 4,767.41 | 8.42 | 10.29 | 14.92 | 19.18 | 1,680 | 0 |
| 100 | 257,899 | 4,295.73 | 19.20 | 23.00 | 34.10 | 43.78 | 1,920 | 0 |
| 200 | 269,563 | 4,487.42 | 38.30 | 44.08 | 62.70 | 77.69 | 2,640 | 0 |

### 2 consumers

| VUs | Requests | req/s | med (ms) | avg (ms) | p90 (ms) | p95 (ms) | max (ms) | Failed |
|---|---|---|---|---|---|---|---|---|
| 10 | 192,801 | 3,213.20 | 2.33 | 2.95 | 4.87 | 6.21 | 311.23 | 0 |
| 50 | 241,344 | 4,007.37 | 10.19 | 12.20 | 17.30 | 21.33 | 2,310 | 0 |
| 100 | 260,445 | 4,323.32 | 19.96 | 22.81 | 30.81 | 36.27 | 1,940 | 0 |
| 200 | 278,328 | 4,637.24 | 37.79 | 42.74 | 61.91 | 73.62 | 2,120 | 0 |

### Clicks saved and batch saves

| Consumers | Redirects | Rows saved | Not saved | Save time per batch | Rows/s |
|---|---|---|---|---|---|
| 1 | 1,046,569 | 769,173 | 277,396 (26.5%) | about 192–202 ms | about 2,500–2,600 |
| 2 | 972,918 | 964,242 | 8,676 (0.9%) | about 209–249 ms | about 2,000–2,400 per consumer |

## Current setup and open items

- `ClickEventWorker:ConsumerCount` (2) and `ClickEventWorker:BatchSize` (500)
  are configurable.
- Clicks still in the queue are lost if the process crashes. Draining the queue
  on a normal shutdown is still to do.
- Section 7, 2 consumers, is the baseline for the Redis cache work.