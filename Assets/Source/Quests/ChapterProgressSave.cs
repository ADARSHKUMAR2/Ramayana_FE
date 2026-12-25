using UnityEngine;

namespace Source.Quests
{
    /// <summary>
    /// Persists chapter unlock and completion state in <see cref="PlayerPrefs"/> so players
    /// can resume from any unlocked chapter in the main menu.
    /// </summary>
    public static class ChapterProgressSave
    {
        private const string UnlockKeyPrefix = "Ramayana_ChapterUnlocked_";
        private const string CompletedKeyPrefix = "Ramayana_ChapterCompleted_";
        private const string HighestUnlockedIndexKey = "Ramayana_HighestUnlockedChapterIndex";

        public static bool IsChapterUnlocked(ChapterDefinition chapter, int chapterIndex)
        {
            if (chapterIndex < 0) return false;
            if (chapterIndex == 0) return true;

            if (PlayerPrefs.GetInt(HighestUnlockedIndexKey, 0) >= chapterIndex)
            {
                return true;
            }

            string key = UnlockKeyPrefix + GetChapterKey(chapter, chapterIndex);
            return PlayerPrefs.GetInt(key, 0) == 1;
        }

        public static bool IsChapterCompleted(ChapterDefinition chapter, int chapterIndex)
        {
            if (chapterIndex < 0) return false;

            string key = CompletedKeyPrefix + GetChapterKey(chapter, chapterIndex);
            return PlayerPrefs.GetInt(key, 0) == 1;
        }

        public static void UnlockChapter(ChapterDefinition chapter, int chapterIndex)
        {
            if (chapterIndex < 0) return;

            string key = UnlockKeyPrefix + GetChapterKey(chapter, chapterIndex);
            PlayerPrefs.SetInt(key, 1);

            int highest = PlayerPrefs.GetInt(HighestUnlockedIndexKey, 0);
            if (chapterIndex > highest)
            {
                PlayerPrefs.SetInt(HighestUnlockedIndexKey, chapterIndex);
            }

            PlayerPrefs.Save();
        }

        public static void MarkChapterCompleted(ChapterDefinition chapter, int chapterIndex)
        {
            if (chapterIndex < 0) return;

            UnlockChapter(chapter, chapterIndex);

            string key = CompletedKeyPrefix + GetChapterKey(chapter, chapterIndex);
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
        }

        public static void UnlockChapterInCampaign(CampaignDefinition campaign, int chapterIndex)
        {
            ChapterDefinition chapter = GetChapterAt(campaign, chapterIndex);
            UnlockChapter(chapter, chapterIndex);
        }

        public static void MarkChapterCompletedInCampaign(CampaignDefinition campaign, int chapterIndex)
        {
            ChapterDefinition chapter = GetChapterAt(campaign, chapterIndex);
            MarkChapterCompleted(chapter, chapterIndex);
        }

        // Old saves and new clears use the same source of truth, including after a replay.
        public const int FirstClearPunya = 100;
        public static int EarnedPunya(CampaignDefinition campaign)
        {
            if (!campaign || campaign.Chapters == null) return 0;
            int total = 0;
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < campaign.Chapters.Length; i++)
            {
                var chapter = campaign.Chapters[i];
                if (!chapter || !seen.Add(GetChapterKey(chapter, i))) continue;
                if (IsChapterCompleted(chapter, i)) total += FirstClearPunya;
                total += RelicJournal.Bonus(chapter.ChapterNumber);
            }
            return total;
        }

        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey(HighestUnlockedIndexKey);
            PlayerPrefs.Save();
        }

        private static ChapterDefinition GetChapterAt(CampaignDefinition campaign, int chapterIndex)
        {
            if (campaign == null || campaign.Chapters == null) return null;
            if (chapterIndex < 0 || chapterIndex >= campaign.Chapters.Length) return null;
            return campaign.Chapters[chapterIndex];
        }

        private static string GetChapterKey(ChapterDefinition chapter, int chapterIndex)
        {
            if (chapter != null && !string.IsNullOrWhiteSpace(chapter.ChapterId))
            {
                return chapter.ChapterId.Trim();
            }

            return "index_" + chapterIndex;
        }
    }
}
