---
title: Follow a job
description: Ask for long work, watch what it says, and stop it.
sidebar:
  order: 2
---

This guide asks for a job, follows it to its end, and stops one. It uses the kind `write-output`; the steps are the
same for every kind.

## 1. See what can be asked for

```sh
curl -H "Authorization: Bearer $LINKEDART_API_KEY" http://localhost:5300/v1/job-kinds
```

Each kind says what it does, the arguments it takes, the role a person needs, and its steps. See
[job kinds](../../reference/job-kinds/).

## 2. Ask

```sh
curl -X POST http://localhost:5300/v1/jobs \
     -H "Authorization: Bearer $LINKEDART_API_KEY" \
     -H "X-Acting-For: olga" \
     -H "Content-Type: application/json" \
     -d '{
           "kind": "write-output",
           "project": "met-auction",
           "arguments": { "export": "met-auction/catalogues.mrc", "folder": "trial1", "limit": 50 }
         }'
```

The answer is `201 Created` with the job, and a `Location` header with its address:

```json
{
  "id": "jgrhfss9x8x",
  "kind": "write-output",
  "project": "met-auction",
  "arguments": { "export": "met-auction/catalogues.mrc", "folder": "trial1", "limit": 50 },
  "askedBy": "olga",
  "client": "terminal",
  "state": "waiting",
  "askedAt": "2026-12-08T09:32:36.292631+00:00",
  "startedAt": null,
  "endedAt": null,
  "step": null,
  "lines": 0,
  "result": null,
  "error": null,
  "stopAsked": false
}
```

Keep the `id`.

If the request itself is wrong, no job is made and the answer says why:

```json
{
  "title": "The job cannot be asked for as given",
  "status": 400,
  "detail": "\"write-output\" needs \"export\": the export file to read, by its name below the back end's folder of exports"
}
```

## 3. Follow

Ask for the job again every second or two, and for the lines after the last one you have seen:

```sh
curl -H "Authorization: Bearer $LINKEDART_API_KEY" -H "X-Acting-For: olga" \
     http://localhost:5300/v1/jobs/jgrhfss9x8x

curl -H "Authorization: Bearer $LINKEDART_API_KEY" -H "X-Acting-For: olga" \
     "http://localhost:5300/v1/jobs/jgrhfss9x8x/lines?after=0"
```

```json
[
  { "number": 1, "at": "2026-12-08T09:32:36.607514+00:00", "step": "records", "text": "records" },
  { "number": 2, "at": "2026-12-08T09:32:38.509498+00:00", "step": null,
    "text": "use \"full\": 50 records read, 50 written as a work and 50 copies, to met-auction/trial1" },
  { "number": 3, "at": "2026-12-08T09:32:38.512627+00:00", "step": null, "text": "left out whole: 0" }
]
```

A line whose `step` is not `null` begins that step. Remember the highest `number` and pass it as `after` next time.

**Stop following when the job's `state` is an ended one and you have read as many lines as its `lines` says.** Read
the lines once more after you first see an ended state: the last lines may have been said between your two requests.

In outline:

```
seen = 0
loop:
    job   = GET /v1/jobs/{id}
    lines = GET /v1/jobs/{id}/lines?after={seen}
    show each line; seen = the last line's number
    if job.state is done, failed, stopped or interrupted, and seen >= job.lines: finish
    wait a second
```

With the .NET client:

```csharp
var job = await api.AskAsync("olga", new JobRequest("write-output", "met-auction",
    JsonSerializer.SerializeToElement(new { export = "met-auction/catalogues.mrc", folder = "trial1", limit = 50 })));

var seen = 0;
while (true)
{
    job = await api.JobAsync("olga", job.Id);
    foreach (var line in await api.LinesAsync("olga", job.Id, after: seen))
    {
        Console.WriteLine(line.Step is null ? "  " + line.Text : "STEP " + line.Step);
        seen = line.Number;
    }
    if (job.Ended && seen >= job.Lines) break;
    await Task.Delay(1000);
}
```

### Show how far it has got

Each time you ask for the job while it runs, it carries `progress` and, where there is one, an `estimate`:

- say the step and which it is: "reconcile, step 3 of 11";
- where `progress.done` is set, say the count, with a bar when there is a `total` and the rate when there is not:
  "1,500 of 3,984" or "40,000,000 triples, 310,000 a second";
- where `estimate.end` is set, say when: "expected to end about 10:19". Where only `estimate.stepEnd` is set, say it of
  the step. Where neither is, say nothing of the time: there is nothing to base it on yet.

The fields: [the job while it runs](../../reference/jobs/#while-it-runs).

## 4. Read how it ended

| `state` | Read |
| --- | --- |
| `done` | `result`: a few figures of what was done; its shape is the kind's |
| `failed` | `error`: why, in words for a person; the lines have the detail |
| `stopped` | `error` says it was stopped as asked |
| `interrupted` | `error` says the back end stopped while it ran |

## 5. Stop one

```sh
curl -X POST -H "Authorization: Bearer $LINKEDART_API_KEY" -H "X-Acting-For: olga" \
     http://localhost:5300/v1/jobs/jgrhfss9x8x/stop
```

A waiting job comes back `stopped`. A running job comes back still `running` with `stopAsked: true`, and becomes
`stopped` within a moment: keep following it. What it had written by then is left as it was. A job that has already
ended answers `409`.

## From the terminal

The toolkit's own command line does all of the above:

```sh
export LINKEDART_API=http://localhost:5300
export LINKEDART_API_KEY=…          # this client's key
export LINKEDART_API_AS=olga

Align job kinds
Align job ask --kind write-output --dataset met-auction \
      --arg export=met-auction/catalogues.mrc --arg folder=trial1 --arg limit=50 --follow
Align job list --dataset met-auction
Align job show jgrhfss9x8x
Align job stop jgrhfss9x8x
```

`--follow` prints the lines as they are said and exits `0` when the job is done, `1` otherwise. `show` and `list`
say how far a running job has got and when it is expected to end, where the back end can say.
