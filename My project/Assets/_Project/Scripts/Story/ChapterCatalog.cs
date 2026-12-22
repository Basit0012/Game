using System;
using EndlessHallway.Finale;
using UnityEngine;

namespace EndlessHallway.Story
{
    /// <summary>One loop of the hotel presented as a chapter.</summary>
    [Serializable]
    public sealed class ChapterInfo
    {
        public int loop;
        public string numeral;
        public string title;
        [TextArea(1, 3)] public string objective;
        [Tooltip("Daniel's thought when the chapter begins. Shown as narration, not speech.")]
        [TextArea(1, 3)] public string arrivalLine;

        [Header("Imogen's case notebook")]
        [Tooltip("Date line at the top of this loop's notebook page.")]
        public string notebookDate;
        [Tooltip("Imogen's entry. Revealed in the desk notebook from this loop on, and saved once read.")]
        [TextArea(3, 8)] public string notebookEntry;

        public string NotebookFlag => ChapterCatalog.NotebookFlagFor(loop);
        public bool HasNotebookPage => !string.IsNullOrWhiteSpace(notebookEntry);
    }

    /// <summary>Objective text for a finale stage.</summary>
    [Serializable]
    public sealed class FinaleObjective
    {
        public FinaleStage stage;
        [TextArea(1, 2)] public string objective;
    }

    /// <summary>
    /// Chapter titles, objectives and arrival lines for the eight loops and the attic. Lives at
    /// Resources/Story/Chapters so writers can edit it in the Inspector; when the asset is missing
    /// the built-in defaults below are used, so the game never shows an empty card.
    /// </summary>
    [CreateAssetMenu(menuName = "The Endless Hallway/Chapter Catalog", fileName = "Chapters")]
    public sealed class ChapterCatalog : ScriptableObject
    {
        public const string ResourcePath = "Story/Chapters";
        public const string DanielSpeaker = "DANIEL";
        public const string NotebookFlagPrefix = "notebook_page_";

        public static string NotebookFlagFor(int loop) => NotebookFlagPrefix + loop;

        public ChapterInfo[] chapters = Array.Empty<ChapterInfo>();
        public ChapterInfo attic = new ChapterInfo();
        public FinaleObjective[] finaleObjectives = Array.Empty<FinaleObjective>();

        [Tooltip("Eyebrow shown when Loop 1 begins again after a mistake.")]
        public string repeatSuffix = "AGAIN";

        private static ChapterCatalog _loaded;

        public static ChapterCatalog Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<ChapterCatalog>(ResourcePath);
            if (_loaded == null)
            {
                _loaded = CreateInstance<ChapterCatalog>();
                _loaded.name = "Chapters (built-in)";
                _loaded.FillDefaults();
            }

            return _loaded;
        }

        public ChapterInfo GetChapter(int loop)
        {
            for (int i = 0; i < chapters.Length; i++)
            {
                if (chapters[i] != null && chapters[i].loop == loop) return chapters[i];
            }

            return new ChapterInfo { loop = loop, numeral = loop.ToString(), title = "LOOP " + loop, objective = DefaultObjective };
        }

        public string GetFinaleObjective(FinaleStage stage)
        {
            for (int i = 0; i < finaleObjectives.Length; i++)
            {
                if (finaleObjectives[i] != null && finaleObjectives[i].stage == stage) return finaleObjectives[i].objective;
            }

            return null;
        }

        public const string DefaultObjective = "Walk the hallway. If anything has changed, go back to the plaque. If nothing has, go on: take the lift up.";

        public void FillDefaults()
        {
            chapters = new[]
            {
                Make(1, "I", "CHECK-IN", DefaultObjective,
                    "Fifty years. Same carpet. Same smell of rain."),
                Make(2, "II", "ROOM 4B", "Look closely. Go back if something is wrong. Go on if it is not.",
                    "Her door is still here. I don't want to look at it."),
                Make(3, "III", "CLAIM 4471-M", "Check the lobby as well as the corridor. Any change counts.",
                    "Eleven pins. She counted them every night. So did I."),
                Make(4, "IV", "THE LORI", "Listen as well as look. A sound can be the change.",
                    "She hummed when it rained. I can almost hear it."),
                Make(5, "V", "THREE RINGS", "Doors, frames, numbers. Go back at the first thing that is wrong.",
                    "The lobby phone rang three times. I let it ring."),
                Make(6, "VI", "WET WALLS", "The hotel is trying harder. Trust what you saw last time.",
                    "The walls were wet the morning she was gone. They are wet again."),
                Make(7, "VII", "THE SECOND SUBJECT", "Read what is written. Words can change too.",
                    "Second subject: I. Hale. Her name, under mine."),
                Make(8, "VIII", "MUD KAR DEKHO", "One more hallway. Look back if you have to.",
                    "Whatever follows me walks the way I walk."),
            };

            attic = Make(9, "IX", "THE LEDGER", "The lift is waiting. Ride it up to the attic.",
                "Marrow's ledger is up there. Every name that never left.");

            finaleObjectives = new[]
            {
                new FinaleObjective { stage = FinaleStage.AtticUnlocked, objective = "The lift is waiting. Ride it up to the attic." },
                new FinaleObjective { stage = FinaleStage.StaircaseClimb, objective = "Keep climbing." },
                new FinaleObjective { stage = FinaleStage.AtticEntered, objective = "Find the portrait and the ledger." },
                new FinaleObjective { stage = FinaleStage.PortraitExamined, objective = "Find the ledger." },
                new FinaleObjective { stage = FinaleStage.LedgerRead, objective = "Something is coming up the stairs." },
                new FinaleObjective { stage = FinaleStage.ObserverApproach, objective = "Do not look away." },
                new FinaleObjective { stage = FinaleStage.FaceRevealed, objective = "Burn the ledger, or leave him." },
                new FinaleObjective { stage = FinaleStage.EndingChoice, objective = "Burn the ledger, or leave him." },
            };
        }

        private static ChapterInfo Make(int loop, string numeral, string title, string objective, string line)
        {
            ChapterInfo chapter = new ChapterInfo { loop = loop, numeral = numeral, title = title, objective = objective, arrivalLine = line };
            if (loop >= 1 && loop <= DefaultNotebook.Length)
            {
                chapter.notebookDate = DefaultNotebook[loop - 1][0];
                chapter.notebookEntry = DefaultNotebook[loop - 1][1];
            }

            return chapter;
        }

        /// <summary>Fills notebook fields that are still empty, keeping any text a writer changed.</summary>
        public bool FillMissingNotebookPages()
        {
            bool changed = false;
            for (int i = 0; i < chapters.Length; i++)
            {
                ChapterInfo chapter = chapters[i];
                if (chapter == null || chapter.loop < 1 || chapter.loop > DefaultNotebook.Length) continue;
                if (string.IsNullOrWhiteSpace(chapter.notebookEntry))
                {
                    chapter.notebookDate = DefaultNotebook[chapter.loop - 1][0];
                    chapter.notebookEntry = DefaultNotebook[chapter.loop - 1][1];
                    changed = true;
                }
            }

            return changed;
        }

        // Imogen Hale's case notes, one page per loop. Canon lives in Documentation/StoryBible.md.
        private static readonly string[][] DefaultNotebook =
        {
            new[] { "3 OCTOBER 1974", "Claim 4471-M. Eleven residents of Marrow Point reported missing since 1951. No forced entry. No bodies. The owner, Aurelio Marrow, says they \"checked out\". He keeps a ledger he will not show me." },
            new[] { "7 OCTOBER 1974", "Room 4B is ours for as long as the claim runs. Daniel jokes that the hallway is longer every night. I measured it. Sixty metres on Monday. Sixty-one tonight." },
            new[] { "11 OCTOBER 1974", "The lobby board has eleven pins, one for each missing name. The night clerk adds none and removes none. This morning I counted twelve. By lunch there were eleven again." },
            new[] { "14 OCTOBER 1974", "Rain. I hummed the lori for Dan until he slept. Afterwards I heard it again from the corridor, one beat behind me, as if someone were learning it." },
            new[] { "18 OCTOBER 1974", "The lobby phone rang three times at two in the morning. Nobody on the line, only rain. Marrow says the phone is not connected. I checked. It is not." },
            new[] { "21 OCTOBER 1974", "The rule, as near as I can tell: the building changes one thing and waits to see if you notice. If you notice, turn back. If you walk past it, it keeps you." },
            new[] { "24 OCTOBER 1974", "I found the ledger in the attic. Every name has a room, a date, and a second column: the one who walked away. The newest line was still wet. It was not a name I knew yet." },
            new[] { "26 OCTOBER 1974", "If you are reading this, Dan, you came back. Don't look for me in the rooms. Look at whatever follows you. It is only as heavy as you let it be. — I." },
        };
    }
}
