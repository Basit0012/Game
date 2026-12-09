# Implementation Status: staircase triggers moved to the elevator

Branch `feat/production-vertical-slice`. The staircase is now scenery. Its meshes, materials, lights and colliders are unchanged. All forward progress goes through the existing lobby elevator: one call button, one interior ride button, and no new buttons.

## 1. What the stair area used to do

The hotel has no trigger colliders near the stairs. The "stair triggers" were position checks in code, plus one plaque.

| # | Old stair-area trigger | Where | What it did |
|---|---|---|---|
| 1 | Go On walking line | `LoopManager.EvaluatePlayerMovementThresholds`: `z >= goOnThresholdZ` (61.8) after the observation checkpoint | Submitted **Go On**, then **teleported the player to the lobby start** (-11.5 z) |
| 2 | Go Back walking line | the same method: `z <= goBackThresholdZ` (1.2) | Submitted **Go Back**, then teleported the player to the lobby start |
| 3 | `DecisionPlaque_GoOn` | brass plaque at the stair foot (1.62, 1.42, 61.96) | Interact → `SubmitDecision(GoOn, true)` → lobby teleport |
| 4 | Stair-climb start | `FinaleStaircase.Update`: `z >= 62.18 && y < 1.6` once the attic was unlocked | `FinaleManager.NotifyStaircaseStarted` plus the Observer following up the steps |
| 5 | Attic entry | `FinaleStaircase.Update`: `y >= 3.35 && z >= 71.2` | `FinaleManager.NotifyPlayerEnteredAttic` → finale stage AtticEntered |
| 6 | Attic door on unlock | `FinaleStaircase.UnlockAttic` / `FinaleManager.UnlockAtticSequence` | Opened the stair-top attic door |

**Cause of the repeated spawning:** every decision called `BeginLoop(..., repositionPlayer: true)`. That covered triggers 1–3, the debug keys, and the failure path. Each call ran `ResetPlayerToLobbyStart`, so the player was put back at the same spawn point after every loop.

## 2. Where each function lives now

| Old trigger | New elevator implementation |
|---|---|
| 1 Go On line | **`ElevatorLoopTransit`** (new, `Scripts/Interaction/ElevatorLoopTransit.cs`, on the elevator's `CallButtonPanel`). It listens to `InteractableElevator.OnStateChanged`. At 85% of a ride, with the player in the cabin and the hallway walked, it calls `LoopManager.SubmitDecision(GoOn, repositionPlayer: false)`. The next loop forms while the passing shaft hides the lobby, and the gate opens on the "next floor". The walking line is off (`LoopManager.useWalkingDecisionLines = false`). The observation checkpoint (walking 18–48 m into the corridor) is still tracked. |
| 2 Go Back line | Off. Go Back is now only the **`DecisionPlaque_GoBack`** plaque at the corridor start. It now submits with `repositionPlayer: false`, so the player stays where they are. Prompt: "Go Back (Something has changed)". |
| 3 `DecisionPlaque_GoOn` | **Removed** from the scene. `Phase5AnomalySetupEditor` no longer rebuilds it and deletes it from older scenes. |
| Early ride | If the player rides before walking the hallway, the elevator works but nothing is decided. A toast says "The brass counter doesn't move. You haven't walked the hallway yet." (outcome `NotObserved`). |
| Failed decision | The hotel resets to Loop 1 **around the player** (no teleport). Because the ride is in the cabin, the Observer appears through `LoopManager.SetFailureObserverAnchor` at a fixed lobby spot (-2.4, 0.05, -1.0) facing the gate, not 9 m "ahead" inside a wall. |
| 4 Stair-climb start | Off (`FinaleStaircase.stairClimbEnabled = false`). The stair geometry and `TotalSteps` are untouched. The Observer stair-follow beat is dropped. The Observer's attic approach still starts after the portrait and ledger (`TryBeginObserverApproach`), as before. |
| 5 Attic entry | **`ElevatorLoopTransit`**, attic route. Once Loop 8 is cleared (`FinaleStage.AtticUnlocked`), the interior prompt reads "Press for the Attic". The ride fades to black and places the player at **one defined attic arrival point (0, 3.65, 71.6)**, then calls the new `FinaleManager.ArriveInAtticByElevator()` → `NotifyPlayerEnteredAttic`. That closes the attic door and saves as before. |
| 6 Attic door | Stays shut when the attic unlocks (it is the stair-side door, and the stairs lead nowhere). The physical stair barrier is still removed on unlock, so the stairs remain walkable scenery. |

**Text changes:**
- Default objective: "…go back to the plaque. If nothing has, go on: take the lift up."
- Attic objective: "The lift is waiting. Ride it up to the attic."
- Loop 8 toast and narration now name the lift.
- The interior prompt shows the destination ("Press for Floor N" / "Press for the Attic").

## 3. Rules the flow now keeps

- **Each journey has one defined arrival:** the cabin floor for loops, the attic arrival point for the finale.
- **One outcome per ride:** a `_journeyHandled` latch per ride, on top of the existing 0.65 s decision cooldown.
- **No teleports** on Go On, Go Back or failure. The position is set only on:
  - **New Game / Continue / pause-menu restart:** a checkpoint restore, which deliberately starts at the lobby;
  - **the attic arrival:** the one journey with a different destination.
- **One player and one transit:** `ElevatorLoopTransit` auto-installs once per scene through `EnsureForScene` and is `DisallowMultipleComponent`.
- **Save:** reaching a loop by elevator writes the checkpoint through the existing `BeginLoop` path, so Continue restores the loop. The attic arrival saves through `NotifyPlayerEnteredAttic`, unchanged.
- **Horror:** chapter- and location-driven as before. `HorrorDirectorRuntime` still blocks random scares during an elevator ride and in the stair zone.

## 4. Tests

New: `Tests/PlayMode/ElevatorLoopFlowTests.cs`

| Test | Checks |
|---|---|
| L01 | No decision plaque or trigger in the stair area. Walking to the stairs and back neither decides nor teleports. |
| L02 | Riding before walking the hallway: no decision, the player stays in the cabin. |
| L03 | Three consecutive journeys: exactly one handled journey and one decision per ride. Correct rides advance, rides with an anomaly fail in place. The player ends each ride in the cabin, never at the lobby start. One player. |
| L04 | The Go Back plaque keeps the player where they stand. |
| L05 | Loop 8 cleared by elevator. The attic door stays shut and the stairs don't start the finale. The next ride delivers the player to the attic arrival point, and the stage becomes AtticEntered. |
| L06 | Loop reached by elevator → checkpoint → scene reload → Continue restores it. One player, one session, one transit. The elevator keeps working afterwards. |

Updated: `FinaleGameplayTests.F01` now asserts that the stair climb is off and the stair door stays shut after unlock.

Result (2026-12-09): full PlayMode suite **138 / 138 passed** (132 earlier tests + 6 new), zero compile errors.

## 5. Follow-up: fairness after playtest (Loop 2 felt impossible)

The playtest log showed the elevator working correctly. Loop 2 had an anomaly twice (wrong painting, then a blood mark), and riding up counted as "nothing changed", so the counter reset. The game never said what was missed.

- **What you missed:** after a wrong decision, once the failure's story line, a toast names the change and the rule. Example: "You missed it: the painting of the woman with the lamp had been swapped. If anything has changed, use the Go Back plaque by the corridor entrance." A wrong Go Back says that nothing had changed. Text comes from `LoopManager.BuildMissHint` / `DescribeAnomaly`.
- **ANOM_04 (elevator gate stands open)** is no longer rolled at random (`AnomalyManager.IsRetiredFromRandomSelection`). The player always steps out of an open gate now, so it could not be spotted. It can still be forced for tests and debugging.
- Test `ElevatorLoopFlowTests.L07`. Full PlayMode suite: **139 / 139 passed**.
