# Memory and Event Traces

This playthrough follows a commitment to fix a shelf and a correction to the user’s name across three conversations. The transcript and memory IDs come from the [original exported conversation](Transcript.txt). Sam and Alex are fictional test names.

## Short transcript (verbatim)

| Time / session | Speaker | Message |
|---|---|---|
| Day 1, Morning / 1 | You | My name is Sam. I promise to fix my shelf by this afternoon. |
| Day 1, Morning / 1 | Mira | Nice to meet you, Sam. I've noted down that you're planning to fix your shelf this afternoon. |
| Day 1, Evening / 2 | Mira | Hey Sam. I noticed the shelf is still on your list from earlier today—did you manage to get that fixed? |
| Day 1, Evening / 2 | You | I did not fix the shelf. |
| Day 1, Evening / 2 | Mira | No worries, Sam. We can move it to another day if you'd like, or just keep it on the list for now. |
| Day 1, Evening / 2 | You | Did I keep my promise to fix the shelf? |
| Day 1, Evening / 2 | Mira | fix shelf \| Overdue \| due Day 1, Afternoon. |
| Day 1, Evening / 2 | You | Actually, my name is Alex. |
| Day 1, Evening / 2 | Mira | Understood, Alex. I've updated that for you. |
| Day 2, Evening / 3 | Mira | Hey Alex, you still have that shelf to fix from yesterday. How's that coming along? |
| Day 2, Evening / 3 | You | What is my name? |
| Day 2, Evening / 3 | Mira | You told me your name is Alex. |
| Day 2, Evening / 3 | You | What is my hometown? |
| Day 2, Evening / 3 | Mira | I don't have that information yet (hometown). |

Initial generic greeting omitted for brevity; the full export includes it.

## Evidence linking replies to stored events

| User action / request | Memory or event evidence | Displayed reply event |
|---|---|---|
| E003 — name and promise introduced | C# creates M001 (Sam) and M002 (fix shelf, due Day 1 Afternoon) from E003. | E004 |
| E005–E009 — close app, advance twice, reopen | E007 records missed deadline. E009 check-in selects M002 and M001. | E010 |
| E011 — shelf not fixed | M002 updated as outstanding/overdue from E011. | E012 |
| E013 — ask if promise kept | C# retrieves M002 from E011; its revision history includes E007. | E014 |
| E015 — correct name | M001 current value changes to Alex; original Sam retained from E003. | E016 |
| E017–E020 — close, advance a day, reopen | E020 check-in selects M002 and M001. | E021 |
| E022 — ask name | C# retrieves M001 from E015, the correction event. | E023 |
| E024 — ask unknown hometown | C# lookup returns no matching record; no memory ID processed. | E025 |

The unknown query's model-reported reference includes M001, but the authoritative C# retrieval correctly finds no matching record. Similarly, model-reported references are not proof of retrieval; use the C# trace and record revisions to establish the evidence.

## Replay

Start fresh, connect Gemini, and open the app on Day 1 Morning. Enter the first user message above. Close the app, select Next time slot twice and reopen on Day 1 Evening. Enter the next three user messages in sequence. Close the app, select +1 day and reopen on Day 2 Evening. Ask the name and hometown questions, then export through the Memory tab. Natural wording and event IDs may differ in another run.

To test the other outcome, start a new session from a reset prototype with the same initial message, close the app, advance to Day 1 Afternoon, reopen the app and report that the shelf is fixed. The expected status is Completed rather than Overdue. This is a suggested additional check, not part of the recorded transcript above.
