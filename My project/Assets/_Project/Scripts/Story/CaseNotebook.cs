using System.Collections.Generic;
using EndlessHallway.Anomalies;
using EndlessHallway.Interaction;
using EndlessHallway.Progression;
using EndlessHallway.UI;
using UnityEngine;

namespace EndlessHallway.Story
{
    /// <summary>
    /// Imogen Hale's case notebook on the reception desk. It looks the same in every loop, so it
    /// is never mistaken for an anomaly; what changes is how far it has been written. In loop N
    /// it opens on page N, and reading a page records it in the save as a story flag
    /// (notebook_page_N). Earlier pages can be re-read here or from NOTES in the pause menu.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CaseNotebook : MonoBehaviour, IInteractable
    {
        public const string ReadPrompt = "Read Imogen's notebook";
        public const string NewPagePrompt = "Read Imogen's notebook (new page)";

        [SerializeField] private LoopManager loopManager;

        public string PromptText => HasUnreadPage ? NewPagePrompt : ReadPrompt;

        /// <summary>True when this loop's page has not been read in the current run.</summary>
        public bool HasUnreadPage
        {
            get
            {
                ChapterInfo page = CurrentPage();
                return page != null && !IsRead(page);
            }
        }

        private void Awake()
        {
            if (loopManager == null) loopManager = FindFirstObjectByType<LoopManager>();
        }

        public void Interact()
        {
            // The key that closed the notebook must not reopen it on the same press.
            if (Time.frameCount - NotebookView.LastClosedFrame <= 1) return;

            ChapterInfo current = CurrentPage();
            if (current != null && GameSession.Instance != null)
            {
                GameSession.Instance.SetStoryFlag(current.NotebookFlag);
            }

            List<ChapterInfo> pages = GetReadPages();
            if (current != null && !pages.Contains(current)) pages.Add(current);
            pages.Sort((a, b) => a.loop.CompareTo(b.loop));
            int index = current != null ? pages.IndexOf(current) : pages.Count - 1;
            NotebookView.GetOrCreate().Open(pages, index, true);
        }

        /// <summary>This loop's page; the attic shows the last page.</summary>
        public ChapterInfo CurrentPage()
        {
            int loop = loopManager != null ? loopManager.CurrentLoop : 1;
            ChapterInfo chapter = ChapterCatalog.Load().GetChapter(Mathf.Clamp(loop, 1, LoopManager.MaxLoops));
            return chapter != null && chapter.HasNotebookPage ? chapter : null;
        }

        public static bool IsRead(ChapterInfo page)
        {
            return page != null && GameSession.Instance != null && GameSession.Instance.HasStoryFlag(page.NotebookFlag);
        }

        /// <summary>Every page read in this run, in loop order.</summary>
        public static List<ChapterInfo> GetReadPages()
        {
            var pages = new List<ChapterInfo>();
            ChapterCatalog catalog = ChapterCatalog.Load();
            for (int loop = 1; loop <= LoopManager.MaxLoops; loop++)
            {
                ChapterInfo chapter = catalog.GetChapter(loop);
                if (chapter.HasNotebookPage && IsRead(chapter)) pages.Add(chapter);
            }

            return pages;
        }
    }
}
