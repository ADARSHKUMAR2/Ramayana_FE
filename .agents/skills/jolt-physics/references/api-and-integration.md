# JoltPhysics Build, Architecture & Integration Reference

Source repository: `https://github.com/jrouwe/JoltPhysics.git`

## 1. CMake Build & Key Preprocessor Options

Build natively with CMake (`Build/` directory in the repository):

```bash
git clone https://github.com/jrouwe/JoltPhysics.git
cd JoltPhysics
cmake -S Build -B build -DCMAKE_BUILD_TYPE=Release
cmake --build build -j
```

| CMake Flag | C++ Define | Purpose |
|---|---|---|
| `-DDOUBLE_PRECISION=ON` | `JPH_DOUBLE_PRECISION` | Uses `double` for world positions (`RVec3`, `RMat44`) to prevent origin jitter in large worlds. |
| `-DCROSS_PLATFORM_DETERMINISTIC=ON` | `JPH_CROSS_PLATFORM_DETERMINISTIC` | Bit-exact determinism across OS/compilers/CPUs (~8% CPU cost). |
| `-DOBJECT_LAYER_BITS=32` | `JPH_OBJECT_LAYER_BITS=32` | Expands `ObjectLayer` from 16-bit (`65k` layers) to 32-bit. |
| `-DBUILD_SHARED_LIBS=ON` | — | Builds dynamic shared library (`.dll` / `.so` / `.dylib`) for FFI/C# plugins. |

## 2. Core Runtime Systems & Lifecycle

1. **Startup (once per process):**
   - `RegisterDefaultAllocator();`
   - `Factory::sInstance = new Factory();`
   - `RegisterTypes();`
2. **Allocator & Job System:**
   - `TempAllocatorImpl temp_allocator(10 * 1024 * 1024);` — preallocated scratch buffer for `PhysicsSystem::Update` and `CharacterVirtual::ExtendedUpdate`.
   - `JobSystemThreadPool job_system(cMaxPhysicsJobs, cMaxPhysicsBarriers, thread::hardware_concurrency() - 1);`
3. **`PhysicsSystem::Init(...)` Sizing:**
   - `cMaxBodies` (e.g., `1024`–`65536`)
   - `cNumBodyMutexes` (`0` = auto default)
   - `cMaxBodyPairs` & `cMaxContactConstraints`
   - Layer interfaces: `BroadPhaseLayerInterface`, `ObjectVsBroadPhaseLayerFilter`, `ObjectLayerPairFilter`
4. **Teardown:**
   - `UnregisterTypes();`
   - `delete Factory::sInstance; Factory::sInstance = nullptr;`

## 3. Shapes, Queries & Listeners

### Common Collision Shapes
- **Primitives:** `BoxShapeSettings`, `SphereShapeSettings`, `CapsuleShapeSettings`, `CylinderShapeSettings`, `TaperedCapsuleShapeSettings`.
- **Complex Dynamic:** `ConvexHullShapeSettings`, `StaticCompoundShapeSettings`, `MutableCompoundShapeSettings`.
- **Static Environments:** `MeshShapeSettings` (high-poly triangle meshes, static bodies only), `HeightFieldShapeSettings`.
- **Decorators:** `RotatedTranslatedShapeSettings` (offset/rotate child shape relative to body center of mass without adding compound overhead), `ScaledShapeSettings`.

### `NarrowPhaseQuery` (`physicsSystem.GetNarrowPhaseQuery()`)
- **`CastRay`:** Ray/line intersection (`RRayCast` + `RayCastResult` or `CastRayCollector` for all hits).
- **`CastShape`:** Sweeps a `Shape` (`RShapeCast`) along a vector—used for Continuous Collision Detection (CCD), melee/arrow swept checks, and character grounding.
- **`CollidePoint` / `CollideShape`:** Overlap/trigger containment and penetration depth queries.

### `ContactListener`
Attach with `physicsSystem.SetContactListener(&listener)`:
- `OnContactValidate(...)` — runs during narrowphase; return `ValidateResult::AcceptAllContactsForBodyPair` or `RejectContact` (can run on worker threads).
- `OnContactAdded(...)` — first contact manifold created; ideal for queuing impact VFX/audio.
- `OnContactPersisted(...)` — ongoing contact across steps.
- `OnContactRemoved(...)` — contact ended (`SubShapeIDPair`).

## 4. `CharacterVirtual` vs `Character`

| Type | Backing | Best For |
|---|---|---|
| `Character` | Rigid body inside `PhysicsSystem` | AI/NPCs or physics-driven characters that exchange momentum naturally with dynamic props. |
| `CharacterVirtual` | Shape-cast / query driven (`ExtendedUpdate`) | Player controllers needing snappy acceleration, clean step-climbing, slope clamping, zero unwanted bounce, and manual impulse pushing against dynamic bodies. |

## 5. C# / Unity & Godot 4.6 Integration

- **Unity (`JoltPhysicsUnity`):** Community C# bindings bridge `jrouwe/JoltPhysics` into Unity via a native plugin (`.dll` / `.so` / `.dylib`). Compile the native library with matching `DOUBLE_PRECISION` and `OBJECT_LAYER_BITS` flags expected by the managed P/Invoke structs, and step `PhysicsSystem` inside `FixedUpdate`.
- **Godot 4.6+:** Jolt Physics ships built-in as the default 3D physics backend (**Project Settings -> Physics -> 3D -> Physics Engine = Jolt Physics**), eliminating legacy tunneling stacks and joint jitter.
