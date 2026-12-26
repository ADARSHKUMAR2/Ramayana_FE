using UnityEngine;

namespace Source.Quests
{
    // Bonus seals accumulate across clears. An abandoned attempt never grants a combat seal.
    public static class ChapterMastery
    {
        const string Prefix = "Ayodhya.Mastery.v1.";
        const string TitleKey = Prefix + "Title";
        public const int ChapterCount = 15;
        public const int Clear = 1, First = 2, Second = 4;
        public static readonly string[] Titles = {
            "Guardian of Ayodhya", "Forest Sentinel", "Archer of Mithila", "Keeper of the Vow",
            "Shield of Panchavati", "Seeker of Truth", "Lord of Storms", "Rider of the Winds",
            "Ocean Leaper", "Silent Messenger", "Defender of Setu", "Champion of Lanka",
            "Bearer of Hope", "Master of the Bow", "Light of Ayodhya"
        };
        static readonly string[,] Goals = {
            {"Collect both relics", "Land a 3-hit chain"},
            {"Complete the hidden trial", "Land a finisher"},
            {"Collect both relics", "Complete the hidden trial"},
            {"Complete the hidden trial", "Land a 3-hit chain"},
            {"Collect both relics", "Land a finisher"},
            {"Collect both relics", "Complete the hidden trial"},
            {"Strike an enemy with Storm", "Take at most two hits in training"},
            {"Fly the ascent within 22 seconds", "Scout the gate within 22 seconds"},
            {"Climb without missing a ledge", "Cross the ocean without a storm retry"},
            {"Avoid detection during infiltration", "Finish the rooftop run without retrying"},
            {"Protect the builders without a reset", "Avoid missed swings during the defense"},
            {"Parry as Lakshmana", "Land a 5-hit chain"},
            {"Gather all three herbs", "Avoid storms on both flights"},
            {"Counter a volley", "Win without retrying a phase"},
            {"Cross a sun seal within 3 m of its center", "Align before the ship stalls at every seal"}
        };

        public static string Goal(int chapter, int slot) => Goals[chapter-1,slot];
        public static int Count(int mask) => (mask&1)+((mask>>1)&1)+((mask>>2)&1);
        public static string Rank(int mask) => Count(mask) switch
        {
            3 => "GOLD", 2 => "SILVER", 1 => "BRONZE", _ => "UNRANKED"
        };

        public static int Best(CampaignDefinition campaign, int number)
        {
            if (!campaign || campaign.Chapters == null || number < 1 || number > ChapterCount) return 0;
            for (int i=0;i<campaign.Chapters.Length;i++)
            {
                var ch = campaign.Chapters[i];
                if (!ch || ch.ChapterNumber != number) continue;
                if (!ChapterProgressSave.IsChapterCompleted(ch,i)) return 0;
                return Clear | DiscoverySeals(number) | (PlayerPrefs.GetInt(Prefix+number,0)&6);
            }
            return 0;
        }

        static int DiscoverySeals(int chapter)
        {
            int flags = RelicJournal.Flags(chapter);
            bool both = (flags&3)==3, trial = (flags&8)!=0;
            return chapter switch
            {
                1 or 5 => both ? First : 0,
                2 or 4 => trial ? First : 0,
                3 or 6 => (both ? First : 0) | (trial ? Second : 0),
                _ => 0
            };
        }

        static int active, firstEvents, secondEvents;
        public static void Begin(int number)
        {
            active = number;
            firstEvents = secondEvents = 0;
        }

        // The custom chapters own their own flight, stealth and combat state.
        public static void Observe(int number, int goal)
        {
            if (active != number) return;
            if (goal == First) firstEvents++;
            if (goal == Second) secondEvents++;
        }

        public static int Finish(int number, int chain, int finishers)
        {
            if (number != active || number < 1 || number > ChapterCount) return 0;
            active = 0;
            bool first = number switch
            {
                7 or 8 or 12 or 13 or 14 or 15 => firstEvents>0,
                9 or 10 or 11 => firstEvents==0,
                _ => false
            };
            bool second = number switch
            {
                1 or 4 => chain>=3,
                2 or 5 => finishers>0,
                7 => secondEvents<=2,
                8 => secondEvents>0,
                9 or 10 or 11 or 13 or 14 or 15 => secondEvents==0,
                12 => chain>=5,
                _ => false
            };
            int mask = Clear | DiscoverySeals(number) | (first ? First : 0) | (second ? Second : 0);
            string key = Prefix+number;
            int old = PlayerPrefs.GetInt(key,0);
            PlayerPrefs.SetInt(key,old|mask);
            PlayerPrefs.Save();
            return mask;
        }

        public static int Equipped(CampaignDefinition campaign)
        {
            int number = PlayerPrefs.GetInt(TitleKey,0);
            return Best(campaign,number)==7 ? number : 0;
        }

        public static bool SetTitle(CampaignDefinition campaign,int number)
        {
            if (number!=0 && Best(campaign,number)!=7) return false;
            PlayerPrefs.SetInt(TitleKey,number);
            PlayerPrefs.Save();
            return true;
        }
    }
}
