---
name: effekseer-vfx
description: >
  Creates, integrates, and drives particle VFX in Unity with Effekseer (effekseer/Effekseer)
  and EffekseerForUnity (effekseer/EffekseerForUnity): installing the Unity runtime plugin,
  configuring URP EffekseerURPRenderPassFeature and EffekseerSettings, importing and batch-exporting
  .efkefc/.efkproj effects, and scripting EffekseerEmitter, EffekseerSystem.PlayEffect,
  EffekseerHandle, dynamic inputs, triggers, and lifetime cleanup. Use when working with Effekseer
  particle effects, .efkefc files, EffekseerForUnity, or combat/cutscene VFX powered by Effekseer.
  Not for Unreal Niagara (`unreal-niagara`) or custom GLSL/HLSL effect math (`shader-programming`).
---

# Effekseer VFX (Effekseer & EffekseerForUnity)

Author, import, and trigger particle effects built with [Effekseer](https://github.com/effekseer/Effekseer) inside Unity via [EffekseerForUnity](https://github.com/effekseer/EffekseerForUnity).

## When to use

- Installing or troubleshooting `EffekseerForUnity` in a Unity project (Built-in, URP, or HDRP).
- Importing `.efkefc` / `.efkproj` / `.efk` effects (`EffekseerEffectAsset`) or automating CUI exports from `.efkproj`.
- Playing, attaching, tinting, scaling, parameterizing (`SetDynamicInput`, `SendTrigger`, `SetTargetLocation`), or gracefully stopping (`StopRoot`) particle effects from C#.
- Debugging invisible particles under URP (`EffekseerURPRenderPassFeature` / Unity 6 RenderGraph) or mismatched effect scales.

**When *not* to use:** Unreal Engine particle systems (`unreal-niagara`), custom GLSL/HLSL effect math (`shader-programming`), or camera shake / hit-stop juice (`game-feel`).

---

## Workflow

1. **Check project state before writing code.**
   - Inspect `Packages/manifest.json` and `Assets/` to verify whether `EffekseerForUnity` is already installed. Never write unguarded `using Effekseer;` references if the plugin has not been added yet—either install it first or gate optional integration behind `#if EFFEKSEER_PRESENT` / assembly checks.
   - Inspect `ProjectSettings/ProjectVersion.txt` and `ProjectSettings/GraphicsSettings.asset` to confirm Unity version and active pipeline (e.g., Unity 6 / URP 17+).
2. **Install `EffekseerForUnity` if missing.**
   - Via Unity Package Manager (**Add package from git URL**):
     `https://github.com/effekseer/EffekseerForUnity_Release.git?path=Assets/Effekseer`
   - Or import the release `.unitypackage` from `https://github.com/effekseer/EffekseerForUnity/releases`.
   - Avoid pulling the raw development repo directly unless building native C++ plugins (see [references/urp-and-api.md](references/urp-and-api.md)).
3. **Configure `EffekseerSettings` and Render Pipeline.**
   - Create **Assets -> Create -> Effekseer -> Effekseer Settings** (if not present) and confirm it is listed under **Project Settings -> Player -> Preloaded Assets** so `EffekseerSystem` initializes at runtime.
   - Select `RendererType`: prefer `EffekseerRendererType.Unity` (Compute Shader / Unity renderer) for broad cross-platform compatibility—especially on macOS Metal (avoids `GetNativeTexturePtr` issues)—or `Native` (`EffekseerRendererType.Native`) when targeting native C++ rendering.
   - **URP projects:** Open the active **Universal Renderer Data** asset and add **`EffekseerURPRenderPassFeature`** under **Renderer Features** (modern releases define `RecordRenderGraph` directly for Unity 6+ URP RenderGraph, with optional `enableURPRasterPass` on `EffekseerSettings`).
4. **Import `.efkefc` assets & calibrate scale.**
   - Place exported `.efkefc` (or `.efk` / `.efkproj`) plus referenced textures and audio into `Assets/` (keep relative texture/model paths matching what was authored in Effekseer).
   - Unity generates an **`EffekseerEffectAsset`** beside each `.efkefc`. Set baseline size on the `EffekseerEffectAsset` **`Scale`** field in the Inspector rather than applying extreme Transform scales.
5. **Choose the right playback mechanism.**
   - **Follows a moving object** (arrows, weapons, torches, character auras): add **`EffekseerEmitter`** on the GameObject/child Transform and call `Play()` / `StopRoot()`.
   - **World-space one-shot** (hit impacts, bursts, spell detonations): call **`EffekseerSystem.PlayEffect(asset, position)`**, which returns an **`EffekseerHandle`** value type (`struct`). Check `handle.exists` before updating parameters.
6. **Clean up gracefully & drive gameplay parameters.**
   - Prefer **`StopRoot()`** over `Stop()` on looping/continuous effects so already-emitted particles decay naturally instead of vanishing mid-frame.
   - Expose up to 4 runtime floats (`index 0..3`) in Effekseer nodes and drive them via `SetDynamicInput(index, value)`, `SetTargetLocation(pos)` for homing/beams, `SendTrigger(index)` for state transitions, and `SetAllColor(color)` for tint/opacity fades.
7. **Verify.** Confirm clean C# compile, verify `EffekseerURPRenderPassFeature` + `EffekseerSettings` preloading, and check `handle.exists` / particle visibility in Play Mode or scene view.

---

## Patterns

### 1. Attached looping / triggered effect (`EffekseerEmitter`)

```csharp
using Effekseer;
using UnityEngine;

[RequireComponent(typeof(EffekseerEmitter))]
public class ProjectileTrailVfx : MonoBehaviour
{
    [SerializeField] private EffekseerEffectAsset _trailEffect;
    private EffekseerEmitter _emitter;

    private void Awake()
    {
        _emitter = GetComponent<EffekseerEmitter>();
        if (_trailEffect != null) _emitter.effectAsset = _trailEffect;
    }

    public void StartTrail()
    {
        if (_emitter != null && _emitter.effectAsset != null) _emitter.Play();
    }

    public void SetChargeIntensity(float normalized)
    {
        if (_emitter != null && _emitter.exists)
        {
            _emitter.SetDynamicInput(0, Mathf.Clamp01(normalized));
        }
    }

    public void EndTrailGracefully()
    {
        // Stops spawning from root while letting active particles fade out
        if (_emitter != null && _emitter.exists) _emitter.StopRoot();
    }
}
```

### 2. World-space one-shot & handle control (`EffekseerSystem`)

```csharp
using Effekseer;
using UnityEngine;

public static class CombatEffekseerSpawner
{
    public static EffekseerHandle PlayImpact(
        EffekseerEffectAsset asset, Vector3 worldPos, Quaternion rot, Color tint, float uniformScale = 1f)
    {
        if (asset == null) return default;

        EffekseerHandle handle = EffekseerSystem.PlayEffect(asset, worldPos);
        if (handle.exists)
        {
            handle.SetRotation(rot);
            handle.SetScale(new Vector3(uniformScale, uniformScale, uniformScale));
            handle.SetAllColor(tint);
        }
        return handle;
    }
}
```

### 3. Batch-exporting `.efkproj` to `.efkefc` via Effekseer CUI

From the [Effekseer](https://github.com/effekseer/Effekseer) desktop tool, convert source `.efkproj` files into runtime `.efkefc` binaries without opening the GUI:

```bash
Effekseer -cui -in "EffectsSrc/hit_spark.efkproj" -o "Assets/Art/VFX/hit_spark.efkefc"
# Optional magnification factor at export: -m 1.0  | legacy runtime export: -e out.efk
```

---

## Troubleshooting

| Symptom | Likely Cause | Fix |
|---|---|---|
| Nothing renders in Game/Scene view (URP) | Missing URP pass or `EffekseerSettings` not preloaded | Add `EffekseerURPRenderPassFeature` to the active Universal Renderer Data; confirm `EffekseerSettings` is in **Player -> Preloaded Assets**. |
| Invisible in Unity 6 (`6000.x`) URP | Older plugin pass lacks `RecordRenderGraph` | Upgrade to current `EffekseerForUnity_Release` (includes `RecordRenderGraph` + `enableURPRasterPass`), or use URP Compatibility Mode on older builds. |
| Texture / material shows magenta or missing | Relative texture path moved after `.efkefc` export | Re-export `.efkefc` with textures in the expected relative subfolder inside `Assets/` and reimport. |
| Effect far too huge or microscopic | Coordinate scale mismatch between Effekseer & Unity | Adjust `Scale` directly on the imported `EffekseerEffectAsset` in the Inspector (or `handle.SetScale`). |
| Moving character leaves particles behind | Spawned with `EffekseerSystem.PlayEffect` (static point) | Use `EffekseerEmitter` parented to the moving bone/socket, or update `handle.SetLocation(...)` every frame. |
| Particles pop off abruptly on stop | Called `Stop()` instead of `StopRoot()` | Replace `Stop()` with `StopRoot()` so living child particles finish their lifetime. |

## References

- For UPM vs source builds, HDRP/URP pipeline notes, and the full `EffekseerSystem` / `EffekseerHandle` / `EffekseerEmitter` API list, read [references/urp-and-api.md](references/urp-and-api.md).
