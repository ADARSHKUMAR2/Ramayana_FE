using UnityEngine;

namespace Source.Combat
{
    public sealed class StormFunnel : MonoBehaviour
    {
        private readonly Collider[] _targets = new Collider[128];
        private readonly LineRenderer[] _streams = new LineRenderer[7];
        private readonly Vector3[] _points = new Vector3[56];
        private Vector3 _origin;
        private Transform _arrow;
        private Color _tint;
        private float _radius, _age;
        private int _pulses;

        internal static void Launch(Vector3 center, float radius, Color tint, Vector3 origin, Projectile prefab)
        {
            var wind = new GameObject("Vayu • Sky Arrow").AddComponent<StormFunnel>();
            wind.transform.position = center;
            wind._origin = origin;
            wind._radius = radius;
            wind._tint = tint;
            if (prefab && prefab.TryGetComponent<MeshFilter>(out var filter))
            {
                var arrow = new GameObject("Rising arrow");
                arrow.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                arrow.AddComponent<MeshRenderer>().sharedMaterials = prefab.GetComponent<MeshRenderer>().sharedMaterials;
                wind._arrow = arrow.transform;
                wind._arrow.SetParent(wind.transform);
                wind._arrow.SetPositionAndRotation(origin, Quaternion.LookRotation(Vector3.up, Vector3.forward));
            }
        }

        private void Start()
        {
            var fx = DivineCombatVfxRuntime.Instance;
            for (int i = 0; i < _streams.Length; i++)
            {
                var obj = new GameObject("Wind ribbon");
                obj.transform.SetParent(transform, false);
                var line = fx.CreateGlowingBeamLine(obj, i % 2 == 0 ? .105f : .044f, _tint, new Color(1,1,1,0));
                line.positionCount = _points.Length;
                line.useWorldSpace = false;
                line.numCornerVertices = 0;
                line.numCapVertices = 0;
                line.enabled = false;
                _streams[i] = line;
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age < .35f)
            {
                if (_arrow) _arrow.position = _origin + Vector3.up * (_age * 62);
                return;
            }
            if (_arrow && _arrow.gameObject.activeSelf) _arrow.gameObject.SetActive(false);
            float t = _age - .35f;
            if (t >= 3.4f) { Destroy(gameObject); return; }
            if (_pulses < 8 && t >= _pulses * .4f)
            {
                var fx = DivineCombatVfxRuntime.Instance;
                if (_pulses == 0)
                {
                    fx.SpawnMandalaPulse(transform.position, _tint, _radius * 2, 3.2f);
                    fx.SpawnLightningBeamStrike(transform.position + Vector3.up * 18, transform.position,
                        Color.white, _tint, .24f, .35f, false, false);
                }
                if (_pulses % 2 == 0) fx.SpawnGroundDustRing(transform.position, _radius, .8f, _tint);
                fx.SpawnDirectionalSparkShower(transform.position, Vector3.up, Color.white, _tint, 9, 9, .52f);
                PlayerCombat.WindTick(transform.position, _radius, _targets);
                _pulses++;
            }
            float swell = Mathf.SmoothStep(0,1,Mathf.Min(t * 4, (3.4f - t) * 2));
            transform.localScale = Vector3.one * swell;
            transform.rotation = Quaternion.Euler(0, -t * 355, 0);
            for (int i = 0; i < _streams.Length; i++)
            {
                var line = _streams[i];
                if (!line.enabled) line.enabled = true;
                line.startWidth = swell * (i % 2 == 0 ? .11f : .045f);
                line.endWidth = .003f;
                for (int j = 0; j < _points.Length; j++)
                {
                    float u = j / (float)(_points.Length - 1);
                    float a = i * 2.4f + u * 12.56f + .34f * Mathf.Sin(t * 4 + i + u * 5);
                    float radius = _radius * (.14f + u * u * .69f + .034f * i);
                    _points[j] = new Vector3(Mathf.Cos(a)*radius, .09f + u * (5 + .37f*i), Mathf.Sin(a)*radius);
                }
                line.SetPositions(_points);
            }
        }
    }
}
