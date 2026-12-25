using UnityEngine;

namespace Source.Combat
{
    public enum StrikeKind { None, Arrow, Empowered, Solar, Storm, Divine, Counter, Melee, Scripted }

    public partial class CombatHitVfxController
    {
        const string ReducedKey = "Ayodhya.ReducedImpacts";
        public static bool ReducedImpacts
        {
            get => reduced ??= PlayerPrefs.GetInt(ReducedKey, 0) != 0;
            set
            {
                reduced = value;
                PlayerPrefs.SetInt(ReducedKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
        static bool? reduced;

        public const float ChainWindow = 3f;
        public int Chain { get; private set; }
        public int BestChain { get; private set; }
        public int Finishers { get; private set; }
        public float ChainEnd { get; private set; }
        public event System.Action<int, StrikeKind, bool> StrikeConfirmed;
        float lastStorm, nextFinish;
        int lastHitFrame;

        void ResetChain()
        {
            Chain = BestChain = Finishers = 0;
            ChainEnd = nextFinish = 0;
            lastStorm = -1;
            lastHitFrame = -1;
        }

        public void BreakChain()
        {
            ChainEnd = 0;
            Chain = 0;
            StrikeConfirmed?.Invoke(0, StrikeKind.None, false);
        }

        // The late war chapters run their own HP loops and own their cinematic cameras.
        public void ConfirmStrike(StrikeKind kind, bool lethal, Vector3 point, bool scripted = false)
        {
            if (kind == StrikeKind.None || kind == StrikeKind.Scripted || Time.timeScale <= 0) return;
            float now = Time.time;
            // Count simultaneous splash hits once. A persistent cyclone cannot build a
            // full combo on every physics tick.
            bool counted = lastHitFrame != Time.frameCount &&
                (kind != StrikeKind.Storm || now - lastStorm >= .65f);
            if (counted)
            {
                if (kind == StrikeKind.Storm) lastStorm = now;
                lastHitFrame = Time.frameCount;
                Chain = now >= ChainEnd ? 1 : Chain + 1;
                ChainEnd = now + ChainWindow;
                BestChain = Mathf.Max(BestChain, Chain);
            }
            bool finish = lethal && now >= nextFinish &&
                (Chain >= 3 || kind is StrikeKind.Empowered or StrikeKind.Divine or StrikeKind.Solar or StrikeKind.Counter);
            if (!counted && !finish) return;
            if (finish)
            {
                nextFinish = now + 1.2f;
                Finishers++;
                if (!scripted && !ReducedImpacts)
                {
                    var fx = DivineCombatVfxRuntime.Instance;
                    Color tint = StrikeTint(kind);
                    fx.SpawnMandalaPulse(point - Vector3.up, tint, 4.6f, .58f);
                    if (kind is StrikeKind.Divine or StrikeKind.Storm)
                        fx.SpawnLightningBeamStrike(point + Vector3.up * 10, point, Color.white, tint, .23f, .3f, false, false);
                    else if (kind == StrikeKind.Solar)
                        fx.SpawnShockwaveDome(point, tint, 4.4f, .4f);
                    else
                    {
                        var camera = Camera.main;
                        var forward = camera ? camera.transform.rotation : Quaternion.identity;
                        fx.SpawnSlashArc(point, forward * Quaternion.Euler(0,0,38), tint, 2.3f, .32f);
                        fx.SpawnSlashArc(point, forward * Quaternion.Euler(0,0,-38), tint, 2.3f, .32f);
                    }
                    TriggerHitStop(.26f, .19f);
                    TriggerCombatCameraPunch(.17f, 4.6f, .34f);
                }
            }
            StrikeConfirmed?.Invoke(Chain, kind, finish);
        }

        public static Color StrikeTint(StrikeKind kind) => kind switch
        {
            StrikeKind.Storm => new Color(.78f,.67f,1),
            StrikeKind.Divine => DivineAstras.Tint(DivineAstras.Equipped),
            StrikeKind.Solar => new Color(1,.54f,.19f),
            StrikeKind.Empowered => new Color(.45f,.93f,1),
            StrikeKind.Counter => new Color(.46f,1,.78f),
            _ => new Color(1,.81f,.4f)
        };
    }
}
