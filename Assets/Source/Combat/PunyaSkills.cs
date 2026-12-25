using UnityEngine;

namespace Source.Combat
{
    public enum Discipline { Archery, DivineArts, Protection }

    // Single local value for all purchases. The balance is derived from chapter clears.
    public static class PunyaSkills
    {
        const string Key = "Ayodhya.Punya.Ranks.v1";
        public const int MaxRank = 5, Cost = 100;
        public static int Rank(Discipline path) =>
            Mathf.Min(MaxRank, (PlayerPrefs.GetInt(Key, 0) >> (4 * (int)path)) & 15);

        public static int Spent => Cost * (Rank(Discipline.Archery) + Rank(Discipline.DivineArts) + Rank(Discipline.Protection));
        public static float ArrowPower => 1f + .08f * Rank(Discipline.Archery);
        public static float Recharge => 1f - .05f * Rank(Discipline.DivineArts);
        public static float Incoming => 1f - .04f * Rank(Discipline.Protection);

        public static bool TryAdvance(Discipline path, int earned, int expectedRank)
        {
            if ((uint)path > 2 || Rank(path) != expectedRank || expectedRank >= MaxRank || earned - Spent < Cost)
                return false;
            PlayerPrefs.SetInt(Key, PlayerPrefs.GetInt(Key, 0) + (1 << (4 * (int)path)));
            PlayerPrefs.Save();
            return true;
        }
    }
}
