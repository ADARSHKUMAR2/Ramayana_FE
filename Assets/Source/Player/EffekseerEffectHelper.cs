using System.Collections.Generic;
using Effekseer;
using UnityEngine;

namespace Source.Player
{
    /// <summary>
    /// Shared runtime loader and playback helper for Project Ayodhya Effekseer VFX assets
    /// under Assets/Resources/VFX/Effekseer/.
    /// </summary>
    public static class EffekseerEffectHelper
    {
        private const string ResourcesPrefix = "VFX/Effekseer/";
        private static readonly Dictionary<string, EffekseerEffectAsset> AssetCache = new Dictionary<string, EffekseerEffectAsset>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearCacheOnDomainReset()
        {
            AssetCache.Clear();
        }

        public static EffekseerEffectAsset Load(string effectName, EffekseerEffectAsset overrideAsset = null)
        {
            if (overrideAsset != null)
            {
                EnsureLoaded(overrideAsset);
                return overrideAsset;
            }

            if (string.IsNullOrWhiteSpace(effectName)) return null;

            if (AssetCache.TryGetValue(effectName, out EffekseerEffectAsset cached) && cached != null)
            {
                EnsureLoaded(cached);
                return cached;
            }

            EffekseerEffectAsset loaded = Resources.Load<EffekseerEffectAsset>(ResourcesPrefix + effectName);
            if (loaded != null)
            {
                AssetCache[effectName] = loaded;
                EnsureLoaded(loaded);
            }

            return loaded;
        }

        public static bool HasAsset(string effectName, EffekseerEffectAsset overrideAsset = null)
        {
            return Load(effectName, overrideAsset) != null;
        }

        public static EffekseerHandle Play(
            string effectName,
            Vector3 worldPos,
            Quaternion? rotation = null,
            float uniformScale = 1f,
            Color? tint = null,
            EffekseerEffectAsset overrideAsset = null)
        {
            TryPlay(out var handle, effectName, worldPos, rotation, uniformScale, tint, overrideAsset);
            return handle;
        }

        public static bool TryPlay(out EffekseerHandle handle, string effectName, Vector3 worldPos,
            Quaternion? rotation = null, float uniformScale = 1f, Color? tint = null,
            EffekseerEffectAsset overrideAsset = null)
        {
            handle = default;
            EffekseerEffectAsset asset = Load(effectName, overrideAsset);
            if (asset == null || !EffekseerSystem.IsValid || EffekseerSystem.Instance == null)
            {
                return false;
            }

            handle = EffekseerSystem.PlayEffect(asset, worldPos);
            if (!handle.exists) return false;

            if (rotation.HasValue) handle.SetRotation(rotation.Value);
            if (!Mathf.Approximately(uniformScale, 1f))
            {
                handle.SetScale(new Vector3(uniformScale, uniformScale, uniformScale));
            }
            if (tint.HasValue) handle.SetAllColor(tint.Value);

            return true;
        }

        public static void StopGracefully(ref EffekseerHandle handle)
        {
            if (handle.exists)
            {
                handle.StopRoot();
            }
            handle = default;
        }

        private static void EnsureLoaded(EffekseerEffectAsset asset)
        {
            if (asset != null && EffekseerSystem.IsValid && EffekseerSystem.Instance != null)
            {
                asset.LoadEffect();
            }
        }
    }
}
