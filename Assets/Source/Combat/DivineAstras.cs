using UnityEngine;

namespace Source.Combat
{
    public enum DivineAstra { Strike, Agni, Varuna, Indra }

    public static class DivineAstras
    {
        public static DivineAstra Equipped { get; set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Equipped = DivineAstra.Strike;

        public static string Title(DivineAstra art) => art switch
        {
            DivineAstra.Agni => "Agneyastra",
            DivineAstra.Varuna => "Varunastra",
            DivineAstra.Indra => "Aindrastra",
            _ => "Astra Strike"
        };

        public static Color Tint(DivineAstra art) => art switch
        {
            DivineAstra.Agni => new Color(1,.53f,.18f),
            DivineAstra.Varuna => new Color(.22f,1,.8f),
            DivineAstra.Indra => new Color(.82f,.69f,1),
            _ => new Color(.45f,.92f,1)
        };
    }

    public partial class PlayerCombat
    {
        public DivineAstra ActiveAstra => HasStormArts ? DivineAstras.Equipped : DivineAstra.Strike;

        // Use the same target policy as recovery and counters. Companions and quest props
        // may also have Health, but must never trigger a heal or take elemental damage.
        bool ValidAstraTarget(Health h) => h && h != _playerHealth && h.isActiveAndEnabled &&
            h.gameObject.scene == gameObject.scene && !h.IsInvulnerable && !h.IsDefeated &&
            h.GetComponent<IRecoveryEnemy>() != null;

        Health ClosestAstraTarget()
        {
            Health target = null;
            float best = 34 * 34;
            foreach (var h in FindObjectsByType<Health>())
            {
                if (!ValidAstraTarget(h)) continue;
                float d = (h.transform.position - transform.position).sqrMagnitude;
                if (d > best) continue;
                target = h;
                best = d;
            }
            return target;
        }

        void ElementalImpact(DivineAstra art, Vector3 origin, Vector3 point, Health primary)
        {
            var fx = DivineCombatVfxRuntime.Instance;
            Color tint = DivineAstras.Tint(art);
            bool fire = art == DivineAstra.Agni;
            bool water = art == DivineAstra.Varuna;
            float radius = _astraAoERadius * (fire ? 1.65f : 1f);
            fx.SpawnLightningBeamStrike(origin, point, Color.white, tint, .16f, .24f, false, false);
            if (fire) fx.SpawnInfernoBurst(point, radius, tint);
            else if (water) fx.SpawnShockwaveDome(point, tint, radius, .48f);
            else
            {
                fx.SpawnMandalaPulse(point - Vector3.up, tint, radius, .5f);
                fx.SpawnLightningBeamStrike(point + Vector3.up * 16, point, tint, Color.white, .32f, .35f, true, false);
            }

            bool hit = false;
            foreach (var h in FindObjectsByType<Health>())
            {
                if (!ValidAstraTarget(h)) continue;
                Vector3 delta = h.transform.position + Vector3.up - point;
                if (delta.sqrMagnitude > radius * radius) continue;
                hit = true;
                if (water) h.GetComponent<IRecoveryEnemy>().Stagger(1.4f);
                float damage = h == primary ? _astraDamage : _astraAoEDamage;
                h.TakeStrike(fire ? damage + _astraAoEDamage : water ? damage * .75f :
                    h == primary ? damage * 2.5f : damage, StrikeKind.Divine);
            }
            if (water && hit && _playerHealth && !_playerHealth.IsDefeated)
            {
                _playerHealth.Heal(_playerHealth.MaximumHealth * .15f);
                fx.SpawnMandalaPulse(transform.position, tint, 3, .7f, transform);
            }
        }
    }
}
