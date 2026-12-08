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

        public const string DefaultObjective = "Walk the hallway. If anything has changed, go back. If nothing has, go on.";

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

            attic = Make(9, "IX", "THE LEDGER", "The stairs are open. Climb to the attic.",
                "Marrow's ledger is up there. Every name that never left.");

            finaleObjectives = new[]
            {
                new FinaleObjective { stage = FinaleStage.AtticUnlocked, objective = "The stairs are open. Climb to the attic." },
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
            return new ChapterInfo { loop = loop, numeral = numeral, title = title, objective = objective, arrivalLine = line };
        }
    }
}
