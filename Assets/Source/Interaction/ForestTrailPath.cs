using UnityEngine;

namespace Source.Interaction
{
    public class ForestTrailPath : MonoBehaviour
    {
        [SerializeField] private Vector3[] _localWaypoints;
        [SerializeField] private float _trailWidth = 4.4f;
        [SerializeField] private Color _gizmoColor = new Color(0.95f, 0.78f, 0.25f, 0.90f);

        private float[] _cumulativeDistances;

        public int WaypointCount => _localWaypoints != null ? _localWaypoints.Length : 0;
        public float TrailWidth => _trailWidth;
        public float TotalLength { get; private set; }

        private void Awake()
        {
            RebuildLengthCache();
        }

        private void OnValidate()
        {
            RebuildLengthCache();
        }

        public void SetWaypoints(Vector3[] localWaypoints)
        {
            _localWaypoints = localWaypoints;
            RebuildLengthCache();
        }

        public Vector3 GetWorldWaypoint(int index)
        {
            if (_localWaypoints == null || _localWaypoints.Length == 0)
            {
                return transform.position;
            }

            int clamped = Mathf.Clamp(index, 0, _localWaypoints.Length - 1);
            return transform.TransformPoint(_localWaypoints[clamped]);
        }

        public Vector3 EvaluateWorldPoint(float distanceAlongTrail)
        {
            if (_localWaypoints == null || _localWaypoints.Length == 0) return transform.position;
            if (_localWaypoints.Length == 1) return GetWorldWaypoint(0);
            if (_cumulativeDistances == null || _cumulativeDistances.Length != _localWaypoints.Length)
            {
                RebuildLengthCache();
            }

            float d = Mathf.Clamp(distanceAlongTrail, 0f, TotalLength);
            for (int i = 0; i < _cumulativeDistances.Length - 1; i++)
            {
                float d0 = _cumulativeDistances[i];
                float d1 = _cumulativeDistances[i + 1];
                if (d <= d1 || i == _cumulativeDistances.Length - 2)
                {
                    float segLen = Mathf.Max(0.0001f, d1 - d0);
                    float t = Mathf.Clamp01((d - d0) / segLen);
                    Vector3 localPos = Vector3.Lerp(_localWaypoints[i], _localWaypoints[i + 1], t);
                    return transform.TransformPoint(localPos);
                }
            }

            return GetWorldWaypoint(_localWaypoints.Length - 1);
        }

        public Vector3 EvaluateWorldTangent(float distanceAlongTrail)
        {
            float d0 = Mathf.Max(0f, distanceAlongTrail - 0.5f);
            float d1 = Mathf.Min(TotalLength, distanceAlongTrail + 0.5f);
            Vector3 p0 = EvaluateWorldPoint(d0);
            Vector3 p1 = EvaluateWorldPoint(d1);
            Vector3 dir = p1 - p0;
            dir.y = 0f;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
        }

        public void RebuildLengthCache()
        {
            TotalLength = 0f;
            if (_localWaypoints == null || _localWaypoints.Length == 0)
            {
                _cumulativeDistances = null;
                return;
            }

            _cumulativeDistances = new float[_localWaypoints.Length];
            _cumulativeDistances[0] = 0f;
            for (int i = 1; i < _localWaypoints.Length; i++)
            {
                TotalLength += Vector3.Distance(_localWaypoints[i - 1], _localWaypoints[i]);
                _cumulativeDistances[i] = TotalLength;
            }
        }

        private void OnDrawGizmos()
        {
            if (_localWaypoints == null || _localWaypoints.Length < 2) return;

            Gizmos.color = _gizmoColor;
            for (int i = 0; i < _localWaypoints.Length; i++)
            {
                Vector3 wp = transform.TransformPoint(_localWaypoints[i]);
                Gizmos.DrawSphere(wp + Vector3.up * 0.15f, 0.28f);
                if (i < _localWaypoints.Length - 1)
                {
                    Vector3 next = transform.TransformPoint(_localWaypoints[i + 1]);
                    Gizmos.DrawLine(wp + Vector3.up * 0.15f, next + Vector3.up * 0.15f);
                }
            }
        }
    }
}
