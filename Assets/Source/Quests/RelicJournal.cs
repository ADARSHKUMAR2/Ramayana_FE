using UnityEngine;

namespace Source.Quests
{
    public static class RelicJournal
    {
        public const int Chapters = 6, Reward = 25;
        const string Key = "Ayodhya.SacredRelics.v1";
        // Two sacred relics, the hidden sanctuary, then its three trial lights.
        public sealed class Entry
        {
            public readonly string Scene, Sun, Lotus, Sanctuary, Clue;
            public readonly Vector2[] Points;
            public Entry(string scene, string sun, string lotus, string site, string clue, params Vector2[] points)
            {
                Scene = scene; Sun = sun; Lotus = lotus; Sanctuary = site; Clue = clue; Points = points;
            }
        }
        public static readonly Entry[] All = {
            new("Chapter1_Ayodhya","Seal of Raghu","Sarayu Lotus","Court of Dawn",
                "Beyond the palace gates, search both wings of the courtyard. Follow the sunrise to the far corner.",
                new(17,-9),new(-19,12),new(17,18),new(11,15),new(15,11),new(19,12)),
            new("Forest","Hermit’s Disc","Lotus of Stillness","Whispering Hollow",
                "Look back left at the trail entrance. Search east of the path, then west among the trees.",
                new(-12,-19),new(15,14),new(-11,9),new(-7,8),new(-9,2),new(-13,5)),
            new("Chapter3_Mithila","Janaka’s Seal","Silver Lotus","Garden of Vows",
                "Sweep the west entrance and far eastern court. The hidden garden lies northwest of the dais.",
                new(-16,-12),new(17,16),new(-17,15),new(-10,12),new(-15,6),new(-20,10)),
            new("Chapter4_Exile","Crown of Duty","Lotus of Farewell","Silent Court",
                "Search the northeast court before leaving. Look west inside the walls and again beyond the south gate.",
                new(18,12),new(-14,-31),new(-18,-4),new(-17,1),new(-23,-1),new(-22,-7)),
            new("Chapter5_Forest","Ember of Courage","Panchavati Bloom","Firefly Glade",
                "Walk west of the hermitage, then beyond its eastern side. Fireflies gather in the southwest.",
                new(-16,10),new(12,25),new(-14,-8),new(-8,-5),new(-6,-9),new(-12,-9)),
            new("Chapter6_GoldenDeception","Mirror of Truth","Lotus of Hope","Moonlit Bower",
                "Explore southeast of the clearing and northwest behind the hut. Seek the moon seal east of the hut.",
                new(11,-13),new(-15,25),new(11,13),new(8,7),new(13,4),new(14,9))
        };

        // Bits 0 and 1 are relics, 2 is discovering the location, 3 is winning its trial.
        public static int Flags(int chapter) => chapter is >= 1 and <= Chapters
            ? (PlayerPrefs.GetInt(Key,0) >> ((chapter-1)*4)) & 15 : 0;

        public static bool Mark(int chapter, int slot)
        {
            if (chapter < 1 || chapter > Chapters || slot < 0 || slot > 3) return false;
            int old = PlayerPrefs.GetInt(Key,0), bit = 1 << ((chapter-1)*4+slot);
            if ((old & bit) != 0 || (slot == 3 && (Flags(chapter)&4)==0)) return false;
            PlayerPrefs.SetInt(Key,old|bit);
            PlayerPrefs.Save();
            return true;
        }

        public static int Bonus(int chapter)
        {
            int bits = Flags(chapter);
            return Reward * ((bits&1) + ((bits>>1)&1) + ((bits>>3)&1));
        }
    }
}
