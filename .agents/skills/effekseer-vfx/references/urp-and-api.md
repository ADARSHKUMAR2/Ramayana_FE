# EffekseerForUnity Pipeline & API Reference

Source repositories:
- Core tool & format: `https://github.com/effekseer/Effekseer`
- Unity runtime plugin: `https://github.com/effekseer/EffekseerForUnity`

## 1. Installation Options

### Recommended: Package Manager Git URL (Prebuilt Release)
Add via **Window -> Package Manager -> + -> Add package from git URL...**:
```text
https://github.com/effekseer/EffekseerForUnity_Release.git?path=Assets/Effekseer
```
Or download a `.unitypackage` archive from `https://github.com/effekseer/EffekseerForUnity/releases`.

### Source Clone (Only if modifying C++ native plugin)
```bash
git clone https://github.com/effekseer/EffekseerForUnity
cd EffekseerForUnity
git submodule update --init
```
Native build scripts live under `Dev/Cpp/`:
- macOS / iOS: `Dev/Cpp/macosx/Build.sh`
- Windows: `Dev/Cpp/windows/Build.bat` (Visual Studio 2017+)
- Android: `Dev/Cpp/android/Build.bat` (Android NDK)
- WebGL: `Dev/Cpp/webgl/Build.bat`

## 2. Pipeline Integration Checklist

### URP (`Universal Render Pipeline`)
1. Open **Edit -> Project Settings -> Graphics** and inspect the active **URP Asset**.
2. Open its assigned **Universal Renderer Data** (**Forward Renderer Data**).
3. Click **Add Renderer Feature -> EffekseerURPRenderPassFeature** (older versions may list `EffekseerRenderPassFeature`).
4. Open or create `EffekseerSettings` (**Assets -> Create -> Effekseer -> Effekseer Settings**) and verify it appears in **Edit -> Project Settings -> Player -> Other Settings -> Preloaded Assets**.
5. **Unity 6 (`6000.x`) / URP 17+ Render Graph:** Current `EffekseerForUnity` releases (`EffekseerURPRenderPassFeature`) implement `RecordRenderGraph` natively (`AddUnsafePass`, or `AddRasterRenderPass` when `EffekseerSettings.enableURPRasterPass` is enabled).
6. Set **Renderer Type** in `EffekseerSettings`:
   - `EffekseerRendererType.Unity`: Unity/compute-shader rendering path (recommended on macOS Metal to avoid `GetNativeTexturePtr` issues, and cross-platform targets).
   - `EffekseerRendererType.Native`: Direct multithreaded native graphics plugin path for supported platforms.
   - `renderAsPostProcessingStack` (in `EffekseerSettings`): toggle when routing distortion/post-processing order alongside URP volumes.

### HDRP
- Add a **`CustomPassVolume`** and attach **`EffekseerRendererHDRP`**.

## 3. Core C# API (`namespace Effekseer`)

### `EffekseerSystem` (Static Global Manager)
- `EffekseerHandle PlayEffect(EffekseerEffectAsset effectAsset, Vector3 position)`
- `void StopAllEffects()`
- `void SetPausedToAllEffects(bool paused)`

### `EffekseerHandle` (Value-type `struct` for one spawned instance)
Always guard calls with `if (handle.exists)`:
- `bool exists { get; }` — `true` while the instance is active/playing.
- `void Stop()` — immediately halts and clears all particles in this instance.
- `void StopRoot()` — stops root spawning so emitted child particles fade out naturally.
- `void SetLocation(Vector3 location)` / `SetLocation(float x, float y, float z)`
- `void SetRotation(Quaternion rotation)`
- `void SetScale(Vector3 scale)`
- `void SetTargetLocation(Vector3 targetLocation)` — drives homing/beam target nodes.
- `void SetDynamicInput(int index, float value)` — `index` in `0..3`.
- `void SendTrigger(int index)` — fires trigger events authored inside the effect tree.
- `void SetAllColor(Color color)` — multiplies color/alpha across the instance.

### `EffekseerEmitter` (`MonoBehaviour` component)
Use for Transform-bound effects (weapons, arrows, character auras, torches):
- Fields: `effectAsset` (`EffekseerEffectAsset`), `playOnStart`, `isLooping`.
- Properties: `bool exists`.
- Methods: `Play()`, `Play(EffekseerEffectAsset asset)`, `Stop()`, `StopRoot()`, `SetTargetLocation(Vector3)`, `SetDynamicInput(int index, float value)`, `GetDynamicInput(int index)`, `SendTrigger(int index)`, `SetAllColor(Color)`.
