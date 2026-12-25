using UnityEngine;

namespace Source.Combat
{
    public sealed class PranaOrb : MonoBehaviour
    {
        private PlayerCombat _owner;
        private Vector3 _base;
        private float _age, _value;
        private bool _seeking;

        internal static void Spawn(PlayerCombat owner, Vector3 origin, float value)
        {
            var orb = new GameObject("Prana").AddComponent<PranaOrb>();
            orb._owner = owner;
            orb._value = value;
            orb._base = origin + Vector3.up * .75f;
            orb.transform.position = orb._base;
            CreateJewel(orb.transform);
        }

        public static void CreateJewel(Transform parent)
        {
            var fx = DivineCombatVfxRuntime.Instance;
            for (int i = 0; i < 4; i++)
            {
                var ring = new GameObject("Prana • Orbit");
                ring.transform.SetParent(parent,false);
                ring.transform.localRotation = Quaternion.Euler(i*34, i*60, 0);
                var tint = i == 1 ? PlayerCombat.Amber : PlayerCombat.Jade;
                var line = fx.CreateGlowingBeamLine(ring, i == 0 ? .19f : .023f, tint, tint);
                line.useWorldSpace = false;
                line.loop = true;
                line.positionCount = 24;
                for (int j=0; j<24; j++)
                {
                    float a = j*Mathf.PI/12;
                    line.SetPosition(j, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (i==0 ? .048f : .185f));
                }
            }
        }

        private void Update()
        {
            if (!_owner || _age >= 60) { Destroy(gameObject); return; }
            _age += Time.deltaTime;
            transform.Rotate(Vector3.up, Time.deltaTime*120);
            Vector3 destination = _owner.transform.position + Vector3.up;
            if (!_owner.Wounded) _seeking = false;
            if (!_seeking)
            {
                transform.position = _base + Vector3.up * (.12f*Mathf.Sin(3*_age) + Mathf.Max(0, .7f - _age));
                _seeking = _age > .55f && _owner.Wounded && (destination - transform.position).sqrMagnitude < 12.25f;
                return;
            }
            transform.position = Vector3.MoveTowards(transform.position, destination, 10*Time.deltaTime);
            if ((destination-transform.position).sqrMagnitude < .08f && _owner.RestoreLife(_value))
                Destroy(gameObject);
        }
    }
}
