using Source.Combat;
using UnityEngine;

namespace Source.Quests
{
    // Only the loadout is saved. Unlocks are derived from the campaign's existing clear flags.
    public static class AstraProgress
    {
        const string Key = "Ayodhya.Astra.Equipped.v1";
        public static int RequiredChapter(DivineAstra art) => art switch
        {
            DivineAstra.Strike => 0, DivineAstra.Agni => 1,
            DivineAstra.Varuna => 2, DivineAstra.Indra => 4, _ => -1
        };

        public static bool Unlocked(CampaignDefinition campaign, DivineAstra art)
        {
            if (art == DivineAstra.Strike) return true;
            int number = RequiredChapter(art);
            if (!campaign || campaign.Chapters == null || number < 1) return false;
            for (int i = 0; i < campaign.Chapters.Length; i++)
            {
                var chapter = campaign.Chapters[i];
                if (chapter && chapter.ChapterNumber == number)
                    return ChapterProgressSave.IsChapterCompleted(chapter, i);
            }
            return false;
        }

        public static DivineAstra Selected(CampaignDefinition campaign)
        {
            var art = (DivineAstra)PlayerPrefs.GetInt(Key, 0);
            return Unlocked(campaign, art) ? art : DivineAstra.Strike;
        }

        public static bool Equip(CampaignDefinition campaign, DivineAstra art)
        {
            if (!Unlocked(campaign, art)) return false;
            PlayerPrefs.SetInt(Key, (int)art);
            PlayerPrefs.Save();
            DivineAstras.Equipped = art;
            return true;
        }
    }
}
