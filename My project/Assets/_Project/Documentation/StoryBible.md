# The Endless Hallway: Story Bible

The canon for every line of text in the game. When the prologue, a chapter card, a notebook
page, a toast or the finale says something, it has to agree with this page. If you change the
story, change it here first.

## Premise

**Marrow Point Residences, October 1974.** Daniel Reyes lives in room 4B with his wife,
Imogen Hale, an insurance investigator working Claim 4471-M. The building's owner, Aurelio
Marrow, keeps a ledger of everyone who came to Marrow Point and never left.

One stormy night the lobby phone rings three times. It is Imogen, somewhere in the building:
*"Daniel... uthao na... main abhi bhi yahin hoon..."* ("Daniel... pick up... I'm still here...").
Daniel looks at the phone and runs out into the rain. By morning 4B is empty, the walls are wet,
and the ledger holds a new line.

**Fifty years later** Daniel comes back for one last night. The hallway loops eight times. The
thing that follows him is the Observer: his own guilt in his own shape. It vanishes when he
looks straight at it.

## Characters

| Name | Who | Where they appear |
|---|---|---|
| **Daniel Reyes** | The player. Ran from the building the night Imogen called. Returns fifty years later. | Chapter arrival lines (`DANIEL`), the wet portrait, the ledger, the Observer's face ("Dan.") |
| **Imogen Hale** | Daniel's wife, investigator on Claim 4471-M. Became the "second subject". | The case notebook, the Incident Report rewrite, the failure toast |
| **Aurelio Marrow** | Owner of Marrow Point. Keeps the ledger. Never seen. | Notebook pages 1, 5 and 7; the attic ledger |
| **The Observer** | Daniel's guilt. Walks the way he walks. Breaks when looked at. | Loop failures, the chase, the attic face reveal |

## Rules of the building

1. Each loop the building may change **one thing**. If something is different, **go back**.
   If nothing is, **go on**. (Imogen, notebook page 6; the noticeboard; the Incident Report.)
2. A mistake sends Daniel back to Loop 1, and the building keeps a scar: the bruise, the twelfth
   pin, then the Incident Report naming Imogen as the second subject.
3. **"Mud kar dekho."** ("Turn around and look.") The Observer cannot stand being looked at.
4. The ledger needs two names for each line: the one who stayed and the one who walked away.

## Timeline

| When | What |
|---|---|
| 1951 onward | Eleven residents vanish. Eleven pins on the lobby board. |
| 3 Oct 1974 | Imogen opens Claim 4471-M at Marrow Point. |
| 7 to 21 Oct 1974 | The hallway grows; the pins miscount; the lori echoes; the phone rings with no line. |
| 24 Oct 1974 | Imogen finds the ledger in the attic. |
| 26 Oct 1974 | Imogen's last page, addressed to Dan. That night the phone rings three times; Daniel runs. |
| Fifty years later | Daniel returns. The game. |

## Chapters

Text lives in `Resources/Story/Chapters.asset` (edit in the Inspector). One chapter per loop.

| Loop | Card | Daniel's arrival line | Notebook date |
|---|---|---|---|
| I | CHECK-IN | Fifty years. Same carpet. Same smell of rain. | 3 October 1974 |
| II | ROOM 4B | Her door is still here. I don't want to look at it. | 7 October 1974 |
| III | CLAIM 4471-M | Eleven pins. She counted them every night. So did I. | 11 October 1974 |
| IV | THE LORI | She hummed when it rained. I can almost hear it. | 14 October 1974 |
| V | THREE RINGS | The lobby phone rang three times. I let it ring. | 18 October 1974 |
| VI | WET WALLS | The walls were wet the morning she was gone. They are wet again. | 21 October 1974 |
| VII | THE SECOND SUBJECT | Second subject: I. Hale. Her name, under mine. | 24 October 1974 |
| VIII | MUD KAR DEKHO | Whatever follows me walks the way I walk. | 26 October 1974 |
| IX (attic) | THE LEDGER | Marrow's ledger is up there. Every name that never left. | (none) |

Objectives stay general (look, listen, read) and never point at a specific anomaly, because
anomalies are chosen at random each loop.

## Imogen's case notebook

The open binder on the lobby reception desk. It looks identical in every loop, so it is never
an anomaly. In loop N it opens on page N. Reading a page saves the flag `notebook_page_N`.
Pages read in this run can be reread from **NOTES** in the pause menu. A New Game clears them.

The pages build one argument: the building takes people, it tests whether you notice, and the
ledger needs someone who walked away. Page 8 is written to Dan, and points him at the Observer,
which sets up the attic.

## Opening cinematic

A narrator (one deep, restrained voice) speaks over Marrow Point at night. It sets the place, the
eleven pins, the stopped clocks, Daniel's return, the humming in the walls, the eight loops, the
rule (*go back* / *go on*) and the thing that walks the way you walk. It never names Imogen and
never tells the night of the phone call: the player learns those from the notebook and the loops.

| Line | Text |
|---|---|
| VO_01 | Marrow Point. The rain has not stopped... since nineteen seventy-four. |
| VO_02 | Eleven names went up on the lobby board. Eleven people who checked in... and never checked out. |
| VO_03 | The clocks still keep time here. They just cannot agree on which night it is. |
| VO_04 | Fifty years later, Daniel Reyes has come back. One night, he tells himself. Only one. |
| VO_05 | Somewhere in the walls... someone is still humming. |
| VO_06 | The hallway will repeat itself. Eight times. Learn its face. |
| VO_07 | If anything has changed... go back. If nothing has... go on. |
| VO_08 | And if something walks the way you walk... turn around. Look at it. It cannot stand to be seen. |
| VO_09 | Welcome back, Mr. Reyes. |

## Endings

| Ending | Choice | Meaning |
|---|---|---|
| **Acceptance** | Burn the ledger | Daniel stops running from what he did. The ledger burns; the Observer rests by the fire. "Daniel Reyes is allowed to rest." |
| **Erosion** | Leave him | Daniel walks away again. The ledger stays, the twelfth pin returns, and the hotel goes back to Loop 1. |

## Language and tone

- Hindi and Urdu lines are Imogen's and Daniel's private language. Keep them short, and
  translated here.
  - *lori*: lullaby.
  - *"Tum jab bhi bulaogi... main aaunga."*: "Whenever you call... I will come."
  - *"Daniel... uthao na... main abhi bhi yahin hoon..."*: "Daniel... pick up... I'm still here..."
  - *"Mud kar dekho."*: "Turn around and look."
- Daniel's lines are short, present tense, and never explain. Imogen's notes are precise:
  dates, counts and measurements, with fear showing only in what she chooses to measure.
- No jump-scare text, no gore. The horror is in what is missing and what is miscounted.

## Where text lives

| Text | File |
|---|---|
| Opening cinematic: shots and cues | `Resources/Story/OpeningCinematic.asset` (built by `Editor/OpeningCinematicBuilder.cs`) |
| Opening cinematic: narration | `Tools/IntroVoiceover/lines.json`, voiced into `Assets/Audio/Intro/Voiceover/` |
| Chapter cards, objectives, arrival lines, notebook pages, finale objectives | `Resources/Story/Chapters.asset` |
| Incident Report, noticeboard, failure toasts | `Scripts/Anomalies/` (NoticeboardPinSystem, LoopManager) |
| Attic portrait, ledger, endings | `Scripts/Finale/` and the attic props in the scene |
