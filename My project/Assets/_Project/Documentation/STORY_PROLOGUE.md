# Story Prologue - The Endless Hallway

Replaces the old camera fly-through opening cinematic. Pressing **New Game** now plays a
story prologue on a dark screen, then drops the player into Loop 1 in the lobby.

## The story

**Marrow Point Residences, October 1974.** Daniel Reyes lives in room 4B with his wife,
**Imogen Hale**. On rainy nights she hums him a lori (lullaby) until he falls asleep.
One night he promises her: *"Tum jab bhi bulaogi... main aaunga."*

Imogen is an investigator on **Claim 4471-M**: the building owner **Aurelio Marrow** keeps
a ledger of everyone who came to Marrow Point and never left. She reads too deep, and
the ledger reads her back.

During a storm, the lobby phone rings three times. It is Imogen:
*"Daniel... uthao na... main abhi bhi yahin hoon..."* Daniel looks at the phone, and runs out
into the rain. By morning 4B is empty, the walls are wet, and the ledger holds a new name.

**Fifty years later** Daniel comes back for "one last night" to set himself free. But the
building never lets go of someone who left their love behind. The hallway loops eight
times, and the thing following him is only his own shadow (the Observer). It breaks apart
when he looks it in the eye.

### How it ties into the existing game

| Story beat | Already in the game |
|---|---|
| Imogen Hale, investigator | Noticeboard: "Claim 4471-M... Investigator: I. Hale" |
| She became trapped too | Failure toast: "Second subject: I. Hale" |
| Daniel's guilt is the shadow | Finale: "The Observer is Daniel Reyes" |
| Aurelio Marrow's ledger | Attic finale: burn the ledger, Daniel is allowed to rest |
| Wet walls, wet portrait | Wet Daniel portrait, "written in a hand that is still wet" |
| "Mud kar dekho" (look back) | The Observer vanishes when the player looks at it |
| "Kuch badla ho toh wapas mudo" | Loop rule: Go Back if something is different |

## Files

| File | Purpose |
|---|---|
| `Resources/Story/OpeningStory.asset` | All story text, timings and sounds. Edit in the Inspector. |
| `Scripts/Cinematics/OpeningStory.cs` | Data format for the story asset |
| `Scripts/Cinematics/CinematicIntroDirector.cs` | Plays the story, locks/unlocks gameplay, starts Loop 1 |

Removed: `Editor/OpeningCinematicSetupEditor.cs` (built the old camera shots). It is in git history.

## Editing the story

Select `OpeningStory.asset`. Each page has:
- **Chapter**: small heading (place, date). Leave empty for none.
- **Text**: the narration. Use a new line for each phrase.
- **Voice**: Narrator (warm white), Wife (pale blue italic), Caption (grey, used for rules).
- **Hold Seconds**: how long the page stays.
- **Cue**: a sound played when the page appears.
- **Start / Stop Lullaby**: start the humming lori, or cut it with a tape-stop effect.

## Controls during the prologue

- **Space / Enter / Left click / Gamepad A**: next page
- **Escape**: skip straight to Loop 1

## Audio used (all existing project clips)

Wind bed (`wind1`), lori (`ghostly_humming`), thunder (`impactPlate_heavy_000` at low pitch),
ledger pages (`bookFlip1`), heartbeat, rotary phone (`Phonering-otherend`), Imogen's breath,
door, creak, elevator ding, distant bell (title), single knock (`impactWood_heavy_000`).

To replace these with real voice-over later, drop recorded lines into each page's **Cue**.
