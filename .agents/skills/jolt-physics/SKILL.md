---
name: jolt-physics
description: >
  Builds, configures, and integrates multi-core 3D rigid-body physics and collision detection with
  JoltPhysics (jrouwe/JoltPhysics): CMake build options (JPH_DOUBLE_PRECISION,
  JPH_CROSS_PLATFORM_DETERMINISTIC), PhysicsSystem setup, BroadPhaseLayerInterface and
  ObjectLayerPairFilter collision filtering, BodyInterface batching, ContactListener callbacks,
  NarrowPhaseQuery ray/shape casts, CharacterVirtual controllers, and C#/Unity wrapper integration.
  Use when integrating or scripting JoltPhysics, jrouwe/JoltPhysics, JoltPhysicsUnity, or C++
  Jolt rigid bodies and character controllers. Not for Unity's built-in PhysX (`unity-physics`) or
  engine-neutral timestep tuning (`physics-tuning`).
---

# Jolt Physics (`jrouwe/JoltPhysics`)

Multi-core, deterministic C++17 rigid-body physics and collision detection powered by [jrouwe/JoltPhysics](https://github.com/jrouwe/JoltPhysics).

## When to use

- Setting up or compiling `jrouwe/JoltPhysics` via CMake (native C++ engines, custom simulations, or native `.dll`/`.so`/`.dylib` plugins for C# / Unity via `JoltPhysicsUnity`).
- Initializing `PhysicsSystem`, `TempAllocatorImpl`, `JobSystemThreadPool`, `BroadPhaseLayerInterface`, and `ObjectLayerPairFilter`.
- Creating, batching, or driving `Body` instances via `BodyInterface` and `BodyCreationSettings`.
- Implementing `CharacterVirtual` (query-based) vs `Character` (rigid-body-backed) movement, `NarrowPhaseQuery` sweeps (`CastRay`, `CastShape`), or `ContactListener` callbacks.
- Tuning Godot 4.6+ built-in 3D Jolt settings (`godot-physics`) alongside Jolt-specific constraints/shapes.

**When *not* to use:** Unity built-in PhysX (`unity-physics`), engine-neutral fixed-timestep or tunneling math (`physics-tuning`), or Godot node lifecycle/API (`godot-physics`).

---

## Workflow

1. **Confirm target host & precision requirements.**
   - **Native C++ engine:** Link `Jolt` directly via CMake (`FetchContent` or submodule from `https://github.com/jrouwe/JoltPhysics.git`).
   - **Unity / C# project:** Check `Packages/manifest.json` and `Assets/Plugins/` for managed bindings (`JoltPhysicsUnity` / C wrapper); ensure compiled native plugin flags (`JPH_DOUBLE_PRECISION`, `JPH_OBJECT_LAYER_BITS`) match the C# P/Invoke struct layout bit-for-bit.
2. **Initialize Jolt globals once at startup.**
   - Call `RegisterDefaultAllocator()`, assign `Factory::sInstance = new Factory()`, and call `RegisterTypes()` before constructing any shape or `PhysicsSystem`.
   - Preallocate `TempAllocatorImpl` (e.g., `10 * 1024 * 1024` bytes) and `JobSystemThreadPool` once; reuse both across simulation frames to avoid heap allocations.
3. **Define BroadPhase and Object layers.**
   - Map fine-grained `ObjectLayer` values (e.g., `NON_MOVING`, `MOVING`, `PROJECTILE`, `SENSOR`) to coarse `BroadPhaseLayer` buckets (`BroadPhaseLayerInterface`) so static terrain never wastes broadphase updates or static-vs-static checks.
   - Implement `ObjectVsBroadPhaseLayerFilter` and `ObjectLayerPairFilter`.
4. **Create shapes and bodies through `BodyInterface`.**
   - Build reusable `Shape` objects (`BoxShapeSettings`, `SphereShapeSettings`, `CapsuleShapeSettings`, `MeshShapeSettings` for static world geometry, `RotatedTranslatedShapeSettings` for local offsets).
   - Never `new` or `delete` a `Body` directly—always use `BodyInterface::CreateBody`, `AddBody`, `RemoveBody`, and `DestroyBody`. For bulk level spawning, use `AddBodiesPrepare` / `AddBodiesFinalize`.
5. **Step with fixed timestep & query/listen cleanly.**
   - Advance via `physics_system.Update(fixedDeltaTime, collisionSteps, &tempAllocator, &jobSystem)`. Keep `fixedDeltaTime` constant (e.g., `1.0f / 60.0f`).
   - Use `NarrowPhaseQuery` (`CastRay`, `CastShape`) for line-of-sight and sweeps, and `ContactListener` for gameplay collision validation/events (remember `ContactListener` callbacks can run on worker threads—defer mutations or use thread-safe queues).
6. **Choose `CharacterVirtual` for responsive player characters.**
   - Prefer `CharacterVirtual` over rigid-body `Character` for player/hero movement needing crisp step-climbing, slope limits, zero bounce, and deterministic control, while pushing dynamic bodies via `CharacterVirtual::ExtendedUpdate` + contact listener impulses.
7. **Verify.** Confirm clean CMake/C# build, check `PhysicsSystem::OptimizeBroadPhase()` after initial static level load, and verify zero lock deadlocks or invalid `BodyID` accesses.

---

## Patterns

### 1. Minimal `PhysicsSystem` & layer setup (C++)

```cpp
#include <Jolt/Jolt.h>
#include <Jolt/RegisterTypes.h>
#include <Jolt/Core/Factory.h>
#include <Jolt/Core/TempAllocator.h>
#include <Jolt/Core/JobSystemThreadPool.h>
#include <Jolt/Physics/PhysicsSystem.h>
#include <Jolt/Physics/Body/BodyCreationSettings.h>
#include <Jolt/Physics/Collision/Shape/BoxShape.h>
#include <Jolt/Physics/Collision/Shape/SphereShape.h>

using namespace JPH;

namespace Layers
{
    static constexpr ObjectLayer NON_MOVING = 0;
    static constexpr ObjectLayer MOVING = 1;
    static constexpr uint NUM_LAYERS = 2;
}

namespace BroadPhaseLayers
{
    static constexpr BroadPhaseLayer NON_MOVING(0);
    static constexpr BroadPhaseLayer MOVING(1);
    static constexpr uint NUM_LAYERS = 2;
}

class BPLayerInterfaceImpl final : public BroadPhaseLayerInterface
{
public:
    BPLayerInterfaceImpl()
    {
        mObjectToBroadPhase[Layers::NON_MOVING] = BroadPhaseLayers::NON_MOVING;
        mObjectToBroadPhase[Layers::MOVING]     = BroadPhaseLayers::MOVING;
    }

    uint GetNumBroadPhaseLayers() const override { return BroadPhaseLayers::NUM_LAYERS; }
    BroadPhaseLayer GetBroadPhaseLayer(ObjectLayer inLayer) const override { return mObjectToBroadPhase[inLayer]; }

private:
    BroadPhaseLayer mObjectToBroadPhase[Layers::NUM_LAYERS];
};

class ObjectLayerPairFilterImpl : public ObjectLayerPairFilter
{
public:
    bool ShouldCollide(ObjectLayer inObj1, ObjectLayer inObj2) const override
    {
        if (inObj1 == Layers::NON_MOVING) return inObj2 == Layers::MOVING;
        return true;
    }
};
```

### 2. Creating static & dynamic bodies via `BodyInterface`

```cpp
BodyInterface &bi = physicsSystem.GetBodyInterface();

BoxShapeSettings floorShape(Vec3(100.0f, 1.0f, 100.0f));
BodyCreationSettings floorSettings(
    &floorShape, RVec3(0.0_r, -1.0_r, 0.0_r), Quat::sIdentity(),
    EMotionType::Static, Layers::NON_MOVING);
BodyID floorId = bi.CreateAndAddBody(floorSettings, EActivation::DontActivate);

SphereShapeSettings ballShape(0.5f);
BodyCreationSettings ballSettings(
    &ballShape, RVec3(0.0_r, 4.0_r, 0.0_r), Quat::sIdentity(),
    EMotionType::Dynamic, Layers::MOVING);
BodyID ballId = bi.CreateAndAddBody(ballSettings, EActivation::Activate);

// Optimize broadphase after spawning initial static world geometry
physicsSystem.OptimizeBroadPhase();
```

---

## Gotchas & Troubleshooting

| Symptom | Likely Cause | Fix |
|---|---|---|
| Crash on `CreateBody` or shape construction | `RegisterDefaultAllocator`, `Factory::sInstance`, or `RegisterTypes()` skipped | Call all three once before creating any Jolt shape or `PhysicsSystem`. |
| Deadlock inside `ContactListener` callback | Calling locking `GetBodyInterface()` inside `OnContactAdded` / `OnContactValidate` | Use `GetBodyInterfaceNoLock()` only if safe, or queue `BodyID` events and mutate on main thread after `Update()`. |
| Huge lag spike spawning thousands of props | Calling `AddBody` one-by-one | Batch insert with `AddBodiesPrepare` -> `AddBodiesFinalize`, then call `OptimizeBroadPhase()`. |
| Precision jitter far from `(0,0,0)` | Built with single-precision `float` on large worlds | Enable `-DDOUBLE_PRECISION=ON` (`JPH_DOUBLE_PRECISION`) and match C# bindings if applicable. |
| Unity / C# wrapper ABI crash | Native `.dll`/`.dylib` compiled with mismatched defines | Recompile native library matching wrapper's `JPH_DOUBLE_PRECISION` and `OBJECT_LAYER_BITS` (`16` vs `32`). |
| `TempAllocatorImpl` out-of-memory assert | Too few preallocated bytes for scene constraints | Increase `TempAllocatorImpl` capacity (e.g., `16–64 MB` for heavy scenes). |

## References

- For CMake flags, `ContactListener`, `NarrowPhaseQuery`, `CharacterVirtual` vs `Character`, and Unity C# wrapper setup, see [references/api-and-integration.md](references/api-and-integration.md).
