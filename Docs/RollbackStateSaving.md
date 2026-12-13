# Rollback state saving: recommendation

Status: Phases 0–2 are implemented. Phase 0 added profiler markers. Phase 1 added `EHStateWriter`/`EHStateReader`/`EHStateHash`/`IRollbackState` in `Assets/Scripts/Networking/Rollback/` and `ISerializable.SimId`. Phase 2 made `EHGameSerializationManager` save every slot into a reused `EHStateSnapshot`: bytes for `IRollbackState` objects, cloned holders for the rest. The rollback test compares both kinds. EditMode tests are in `Assets/Scripts/Editor/Tests/`. Phase 3 batches (a) and (b) are done: `EHPhysics2D`, `EHBoxCollider2D`, the `EHSceneComponent`/`EHActor` base fields (used by actors whose holder is `ActorStateHolder`), `EHMovementComponentBase` and `EHMovementComponent` save as bytes. Batch (c) adds `EHLocalGameMode`, `EHPlayerState` (now also saving the combo repeat tracker, which the holder never saved), `EHTrainingController`, `EHPlayableCharacter` (so Kiara, Labrys and Yukari too), `EHGawrGura` and `EHNinomaeIna` (portal and tako arrays restored in place by SimId). Phase 4 is in: the `EHEffect` base (same `BinaryStateType`/`WriteStateFields`/`ReadStateFields`/`ApplyLoadedState` pattern as `EHSceneComponent`; this also moves the plain-holder effects `EHStackableEffect`, `EHComboEffect` and `EHParryEffect`), hit freeze, hitstun, knockback, camera shake, trident hold, Ina tentacle, Kiara fire breath, super attack, special effect, `EHKiaraFireBall`, `EHTako` and `EHHitFX`.
- Hitstun saves the numbers in `FHitData`; its two asset fields (`HitAudioOverride`, `CameraShakeOverride`) are not saved, since nothing reads them from the effect after it starts.
- The special effect's trail sprites are visual only: positions and scales are saved, the sprite is taken from the actor on load. Its sprite renderer and state machine are caches rebuilt from the saved effect manager.
- `EHComboEffect` subscribes to `OnEffectRemoved` mid-match, but that delegate lives in `EHEffectManagerComponent`, which saves it itself (see Phase 5), so the subscription still rolls back.

Phase 5 is in: `EHPhysicsManager` (its HashSet is now a List), `EHHitboxManager`, `EHHitboxComponent`, `EHEffectManagerComponent` and `EHStateMachine` save as bytes.
- **Delegates:** the effect manager and state machine have delegates that are subscribed mid-match, so they save them with `EHStateWriter.WriteEvent`/`EHStateReader.ReadEvent`. The delegate goes in the snapshot's `Events` list and only its index goes in the bytes. Delegates are immutable, so this rolls back exactly like the holders did, with no allocation. It only works on the same machine: before a snapshot can be sent over the network (resync, spectators), these must become `EHSimEvent`s. This means Phase 6 no longer blocks the migration: the remaining components can move over with `WriteEvent`.
- `EHHitboxComponent.OnHitboxEntered` is no longer saved. It is only subscribed once, in `EHAttackComponent.Awake`.
- **Update:** the snapshot list is now `LocalReferences` and also holds Unity assets (`WriteAsset`/`ReadAsset`), so `FHitData.WriteState`/`ReadState` save the whole hit data.
- The obsolete `EHAnimator` stays on the holder path. Only the `YukariArrow` test prefab uses it. `EHChargeCharacterInputComponent` waits for Phase 6, because its base class saves the `OnButtonInputPressed` delegate that Gura's trident subscribes to mid-match.
Scope: how `EHGameSerializationManager` saves and restores game state every simulation tick (60/s), and what to replace the current "clone a state holder object per serializable" approach with.

**Short answer:** move to a **preallocated binary snapshot**. Each serializable writes its own fields into one `byte[]` per ring-buffer slot through a small hand-written `Write`/`Read` pair (one reused writer object over the buffer, no allocations). Object references become stable integer ids. Collections become a count plus items. Delegates are no longer saved: dynamic subscriptions are rebuilt from saved flags after a load. A checksum of the snapshot is a hash over the bytes, which is nearly free and is what the online game will compare to detect desyncs. Migrate one component at a time behind an adapter (section 5), so the existing editor rollback test keeps working throughout.

---

## 1. What the current system costs

### Is it reflection?
No. `EHStateHolder.Clone()` is `MemberwiseClone()` plus the `CopyCollections()` hook, a fast runtime memcpy of the object's fields, both on Mono and IL2CPP. The only reflection is `EHStateChecksum`, which only the editor rollback test runs.

### What does it allocate?
Everything is allocated fresh every tick:

| Source | Per save | Notes |
|---|---|---|
| `EHStateHolder[]` for the frame | 1 array, 8 B × N + header | `SaveGameState` |
| One cloned holder per serializable | N objects, ~40–150 B each | `Clone()` in `SaveGameState` |
| `EHStateMachine.SaveStateHolder` | 2 new arrays + one `FBufferedInput` **object per buffered input** | built fresh, per state machine |
| `EHEffectManagerComponent.SaveStateHolder` | `new List<EHEffect>` | per character |
| `EHSpawnPoolManager.SaveStateHolder` | 2 `Dictionary`s + one `EHQueue` per pool + **one linked-list `Node` per pooled object** | heaviest single item: hundreds of small objects |
| `EHHitboxManager`, `EHPhysicsManager`, `EHHitboxComponent` | List/HashSet copies | |
| `CharacterStats`, `InputWindow`, other `CopyCollections` overrides | array clones | |

**Loading allocates the same again**: `LoadGameStateAtFrame` clones every saved holder before handing it out, and loads such as the spawn pool and effect manager copy their collections a second time.

The match registers every `ISerializable` on every spawned object *and every prewarmed pooled effect/projectile* (`InstantiateObject` → `GetComponentsInChildren<ISerializable>`, `PrewarmSpawnPool`). Per character that is roughly 15–25 components, plus pooled projectiles (~5–8 each) and prewarmed effects (4 per shared effect type). My first guess was ~150–300. **Measured: N = 91 at match start** in the training mode, after prewarming and after removing the spawn pool's double registration. It is logged as `[Rollback] N serializables registered at match start`. Objects that are not prewarmed and get created mid-match add to it.

**Estimate:** with N = 91, roughly 8–15 KB of garbage per save, made of a few hundred small objects. The spawn pool copy is a large share of that and does not shrink with N. Read the real figure from the GC Alloc column of `Rollback.Save`.

- Normal play: 60 saves/s → **~0.5–1 MB/s of garbage**.
- Online rollback of R frames: 1 load + R re-simulated saves in one rendered frame. With R = 7, that is ~8× the garbage, concentrated in the frames that are already the most expensive.
- Editor rollback test: rolls back every frame, plus the reflection checksum, so it is far worse. That is acceptable for a debug tool and should not drive the design.

The CPU cost of the copying itself is small (tens of microseconds). The real problem is the **GC**. Unity uses Boehm, non-generational: every collection scans the whole managed heap. With incremental GC it spreads the cost over several frames, but steady garbage at MB/s still means regular collections, and in a 60 Hz fighting game a 1–5 ms spike lands right in the frame budget, worst of all during rollbacks. The goal is **zero managed allocations per save and per load**.

### Correctness issues the current design invites (these are the bugs we kept finding)
- `MemberwiseClone` is shallow: any collection that is not copied in *both* Save and Load, or in `CopyCollections`, is shared between the live game and the save. Several rollback bugs were exactly this.
- Classes nested inside holders (`FBufferedInput` is a class) need deep copies written by hand.
- Delegates (`UnityAction`) are stored in holders. Restoring them "works" only because the publisher and subscriber objects are never destroyed, and it silently restores *every* subscriber, including non-simulation ones (UI, audio, AI) that subscribed later.
- The checksum must use reflection, because the state is an object graph.

---

## 2. Options compared

All options assume what is already true: every gameplay object is created up front (prewarmed pools), and objects created after a save are destroyed on rollback (`RemoveObjectsCreatedAfterTick`).

### A. Keep holder objects, pool them, copy fields in place
Every ring-buffer slot owns one preallocated holder per serializable. Saving calls `slot.CopyFrom(live)`, a hand-written field copy that `Clear()`s and refills the holder's own collections. Loading calls `live.CopyFrom(slot)`.

- **Allocations:** zero after warm-up, as long as every collection is preallocated and refilled in place.
- **References:** kept as raw C# references. That works locally because objects are pooled, but the state cannot be sent over the network or compared between machines.
- **Collections:** `Clear()` + `AddRange` into the slot's own list. Dictionaries of queues (spawn pool) need care.
- **Delegates:** same problem as today.
- **Checksum:** still needs reflection or a second hand-written hash per holder.
- **Effort:** low. Each holder gets a `CopyFrom`, and each slot/holder pairing must be managed (including serializables added mid-match).
- **Verdict:** fixes GC, but keeps the shallow-copy footguns and gives nothing for online play. A dead end.

### B. Binary snapshot in a preallocated byte buffer (recommended)
Each ring slot owns a `byte[]` (grown only if needed, then reused). Each serializable implements `void WriteState(EHStateWriter w)` / `void ReadState(EHStateReader r)`. The writer is one reused object over the buffer, writing primitives with `BinaryPrimitives` (little endian, floats by their bits).

- **Allocations:** zero. A save is a linear write into an existing array. A load reads it straight back into the live fields, with no intermediate holder objects.
- **Speed:** a few KB per frame. Writes are tight sequential stores, and the Phase 1 benchmark measured **~47 µs for save + hash + load together** for 300 objects / 13.5 KB, with the debug guards on (optimized build on .NET 6, outside Unity; the Mono editor will be slower, IL2CPP similar or faster). That is about 23 µs per direction, with no allocations.
- **References:** written as an `int` id (see section 3).
- **Collections:** count + items. On load, `Clear()` the live list and refill it from ids, with no allocation.
- **Delegates:** not saved (see section 3).
- **Checksum:** hash the bytes (xxHash64/FNV-1a over the slot buffer). That is **~1 µs** for a few KB. It is directly usable for online desync detection, since both peers hash the same snapshot layout. Per-serializable offsets in the slot also let the rollback test say *which* serializable differs. Keep the old reflection checksum only for "which field" drill-down.
- **IL2CPP:** no reflection, no codegen, no `dynamic`. Everything is AOT-safe. `MemoryMarshal`/`Span<T>` are available in Unity 2022.3 (.NET Standard 2.1). `UnsafeUtility` is built into Unity. Raw `unsafe` pointers are optional (they need "Allow unsafe code" on the asmdef).
- **Effort:** medium. Each holder (about 50 classes, mostly 2–10 primitive fields) needs a `Write` and a `Read`. That is mechanical, and a Roslyn source generator could later produce it from the existing holder fields.
- **Risk:** Write and Read must stay in the same field order. The rollback test catches mismatches immediately. A debug-only "type tag + length" header per serializable turns a mismatch into a clear error instead of garbage.

### C. Struct state in preallocated arrays (ECS / "data-oriented" style)
Move all simulation state into plain structs stored in big arrays: `PhysicsState[]`, `MovementState[]` and so on. Snapshotting becomes `Array.Copy`/`memcpy` of a few arrays, the fastest possible save.

- **Pros:** fastest and simplest save/load. The checksum is a hash of the arrays.
- **Cons:** a large refactor of every component's data access, at odds with the current MonoBehaviour-per-component design. The hard parts (references, lists, delegates) still need the same id-based handling as B. Lists inside structs need fixed-capacity buffers.
- **Verdict:** not worth it now. B gets ~90% of the benefit. Individual hot components can adopt this inside B later: a component whose state is a blittable struct writes it with one `WriteBlittable(ref state)`.

### D. Third-party serializers
- **MemoryPack** (Cysharp): very fast, source-generated, supports Unity 2021.3+/IL2CPP, and can deserialize *into an existing instance* (fewer allocations). But it serializes object graphs. Every `MonoBehaviour`/`EHEffect` reference needs a custom formatter that writes an id anyway, delegates still need removing, and you add a Roslyn-generator dependency and its Unity version caveats. The per-type annotations end up as much work as hand-writing B, with less control over allocations.
- **MessagePack-CSharp:** slower than MemoryPack. IL2CPP needs AOT pre-generated resolvers (`mpc`). Larger output. Same reference/delegate problems.
- **`BinaryFormatter` / Unity `JsonUtility` / Newtonsoft:** allocation-heavy, reflection-based, or insecure (`BinaryFormatter` is obsolete). Not suitable per frame.
- **Verdict:** none of them solves the actual hard parts (references to scene objects, delegates). For ~50 small state types, a hand-written (or later self-generated) writer is simpler, allocation-free and fully under our control.

### Summary

| | GC/frame | Save+load CPU | References | Delegates | Cheap checksum | Network-ready | Effort |
|---|---|---|---|---|---|---|---|
| Today (clone) | ~8–15 KB | low | raw refs | saved | no (reflection) | no | — |
| A. pooled holders | 0 | lowest | raw refs | saved | no | no | low |
| **B. byte snapshot** | **0** | **low** | **ids** | **rebuilt** | **yes** | **yes** | **medium** |
| C. struct arrays | 0 | lowest | ids | rebuilt | yes | yes | high |
| D. MemoryPack etc. | low (not 0) | low | custom formatters (ids) | rebuilt | yes | yes | medium + dependency |

---

## 3. Recommended design (option B) in detail

### 3.1 Core types
```csharp
// One per ring-buffer slot. Owns its buffer forever.
sealed class EHSnapshot
{
    public byte[] Buffer = new byte[16 * 1024];
    public int Length;
    public int Frame, Tick;
    public bool IsValid;
    public int[] Offsets = new int[512];   // start offset of each serializable, for per-object diffing
    public ulong Checksum;                 // computed after the save
}

sealed class EHStateWriter   // one instance, reused for every save
{
    byte[] Buffer; int Pos;               // grows Buffer (Array.Resize) only when it overflows: rare, at warm-up
    public void Write(int v);  public void Write(float v);  public void Write(bool v);
    public void Write(in FVector2 v);
    public void WriteBlittable<T>(in T v) where T : unmanaged;   // MemoryMarshal.Write / UnsafeUtility
    public void WriteRef(IEHSimObject o);  // writes o?.SimId ?? -1
}
sealed class EHStateReader { /* mirror of the writer */ }

interface IRollbackState                    // new, sits beside ISerializable during migration
{
    void WriteState(EHStateWriter w);
    void ReadState(EHStateReader r);
}
```
Floats are written by bits (`BitConverter.SingleToInt32Bits`), so the checksum also catches float divergence between machines.

### 3.2–3.4 References, collections, delegates
See section 4: object references become registration-index ids (4.1), collections are written as count + items and read back in place (4.2), and delegates are split into fixed subscriptions (not saved) and simulation events with saved listener lists (4.3).

### 3.5 Unity-side and derived state
Keep the existing split: a component's `Read` restores simulation fields, then `OnAllStatesLoaded` re-applies derived/visual state (transform position from `Position`, `SetActive` from `IsActive`, re-evaluating the Unity Animator at `LastPlayedAnimationHash/Time`, the sprite). The Animator still drives some gameplay fields through curves. Those are already saved as plain fields (`AnimHorizontalSpeed`, `UseGravity`...) and simply become more writes.

### 3.6 Manager changes
- `SaveGameState()`: `ref var w = new EHStateWriter(slot.Buffer)`, then for each serializable `slot.Offsets[i] = w.Pos; s.WriteState(ref w);`, then `slot.Length = w.Pos; slot.Checksum = Hash(slot.Buffer, slot.Length)`.
- `LoadGameStateAtFrame()`: same loop with a reader. **No clone on load:** reading from the bytes never aliases the live state, which removes the whole "hand out a copy so the game doesn't write into the save" problem.
- Expected cost: ~20–25 µs per save including the hash (measured, see option B). Load is similar, plus `OnAllStatesLoaded` (Animator evaluation will dominate). **0 B GC** in steady state.

### 3.7 Rollback test
- Fast path: compare `Checksum` of the replayed save with the original save of the same frame. If equal, done, with no reflection.
- On mismatch: compare the two buffers serializable by serializable using `Offsets`, to name the object (`DescribeSerializable`). Then, for "which field", either fall back to the existing reflection `EHStateChecksum` on a holder snapshot (while holders still exist), or record field names in a debug-only side table written alongside the bytes in the editor.

---

## 4. Your three concerns, answered concretely

### 4.1 Object references: do we have to redo how we reference actors?
**No. Gameplay code keeps its normal C# references.** Only the save/load boundary changes: a reference is turned into an `int` when written, and back into a reference when read.

Why the id is needed at all: a C# reference to an object that stays alive never changes. That is why raw references in holders mostly work today, since pooled objects are never destroyed. References break in three cases, and the binary snapshot hits all three:
1. **Bytes can't hold a reference.** A pointer can't go into a `byte[]`, and must not, because the GC moves objects.
2. **Objects created after the save are destroyed on rollback** (`RemoveObjectsCreatedAfterTick`) and created again during replay. The new instance is a different C# object.
3. **The other player's machine** has its own objects. Only an id means the same thing on both.

**Use the registration index as the id.** `EHGameSerializationManager.SerializedObjectList` already gives every serializable a position in a deterministic order:
- The match setup instantiates characters and the camera in a fixed order, then prewarms pools in a fixed order.
- `GetComponentsInChildren` returns the same order for the same prefab.
- Rollback removes registrations from the end (`RemoveSerializablesAddedAfterTick`), and replay re-adds them in the same order.

So **the index in that list is a stable id**: across reloads, across replays, and on both peers (as long as both run the same match setup). No new counter or GUIDs are needed.

- Add `int SimId { get; set; }` to `ISerializable`. Implement it once in the base classes (`EHSceneComponent`/`EHActor`, `EHEffect`, `EHBaseComponent`, or whatever the shared base is) and set it in `AddSerializable` (= list index).
- `WriteRef(ISerializable x)` writes `x == null ? -1 : x.SimId`. `ReadRef<T>()` returns `(T)SerializedObjectList[id].Serializable` and asserts the type in the editor. It is an array lookup, with no dictionary and no allocation.
- Anything referenced from saved state must itself be a registered serializable. That is already true for actors, characters, effects (pooled `EHEffect` ScriptableObject instances), hitbox components, physics and state machines. A reference to a non-serializable component is turned into its owning actor's id plus a lookup on load. That case should be rare.
- **Assets** (not scene objects) found in state: `FHitData.HitAudioOverride`, `FHitData.CameraShakeOverride`, `FAfterEffectTrailingData.Sprite`. Assets never change during a match, so they don't need the registry. Either write an index into a small `EHRollbackAssetTable` (a ScriptableObject list built in the editor), or avoid saving them. For example, the trailing sprite is visual-only and can be recomputed, and the hit data can be saved as "attack table row + hit index" if it is not edited after being copied.

**Most saved references today are caches that never change after spawn.** These stop being saved entirely and become plain component fields set once at init: `CachedPhysics`, `CachedMovement`, `CachedStateMachine`, `CachedActorPhysics`, `EffectManagerComponent`, `CachedCamera`/`CameraActor`, `AssociatedSpriteRenderer`, `CachedKiara`, `OwningGuraCharacter`/`OwningIna` (set when spawned), `Owner`. Check each one: if it is only assigned in `Initialize`/`Awake`, or when the effect or projectile is activated by a path that is itself replayed, it doesn't need saving. **Saved as ids:** the references that the simulation changes and that must come back exactly:
- `ActiveEffects`
- the hitbox lists
- `AttackedHitboxComponents`
- `ActorsToFreeze`
- Ina's `Portals`/`Takos`
- `Instigator`/`AssociatedActor`/`KnockbackInstigator`/`TargetCharacter`
- `CachedOpponent`/`CachedActorTarget`
- `CachedInaActor`

### 4.2 Arrays and other collections
The binary format removes the copy problems. Bytes can never be shared with the live game, so there is no more shallow/deep copy and no more `CopyCollections`. What remains is **writing them without allocating and reading them back into the same objects**. Rules:

| Kind | Write | Read | Applies to |
|---|---|---|---|
| Fixed-size array allocated at init | length, then each element | assert same length, overwrite elements **in place**; never assign a new array | `CharacterStats`, Ina `Portals`/`Takos` (as ids), `InputWindow`, `SerializedProperties` if made fixed |
| Variable `List<T>` of values | count, then each element | `list.Clear()`, then `Add` (no allocation once capacity is reached) | buffered inputs, `AnimatorPropertyStateList` |
| `List<T>` of references | count, then `WriteRef` each | `Clear()`, then `Add(ReadRef<T>())` | `ActiveEffects`, `HitboxComponentList`, `BoxColliderList`, `AttackedHitboxComponents`, `ActorsToFreeze` |
| `HashSet<T>` | **replace with `List<T>`.** Iteration order of a HashSet of objects depends on hash codes, which differ per run and per machine, a desync risk in the simulation itself | — | `EHPhysicsManager.PhysicsList` |
| `Dictionary<K,V>` | count, then pairs **sorted by key**, or better, replace with an array indexed by a small int key | clear, then refill | `EHStateMachine.PropertyValues` (property ids → array index), `EHSpawnPoolManager` |
| Element is a class (`FBufferedInput`) | make it a `struct`, or write its fields | read into a preallocated pool of instances | `EHStateMachine.BufferedInputs` |
| Linked structures (`EHQueue`, `LinkedList`, `EHPriorityQueue`) | write items in order | clear, then re-enqueue; switch to array-backed versions so play doesn't allocate either | spawn pool queues, `EHAnimator.BufferedButtonInputs`, `EHWorldTimeManager` |

`EHStateWriter` gets helpers so components don't hand-roll these: `WriteList(List<T>)` for unmanaged `T`, `WriteRefList<T>(List<T>)`, `ReadListInto(List<T>)`, `ReadRefListInto<T>(List<T>)`, `ReadArrayInPlace(T[])`.

**Spawn pool:** the best fix is to stop saving it. Whether a pooled object is free follows from its own saved `IsActive`. In `OnAllStatesLoaded`, the pool rebuilds its free lists by walking its objects in creation order. That removes the most expensive save and an entire class of rollback bugs.

### 4.3 Delegates (UnityAction)
The current holders save delegates so that subscriptions made *during* the simulation get undone on rollback. Here is every delegate that is saved today, and who subscribes:

| Publisher.event | Subscribers | Kind |
|---|---|---|
| `EHDamageableComponent.OnDeadEvent` | `EHPlayableCharacter` (init) | fixed |
| `EHDamageableComponent.OnHealthUpdatedEvent` | `EHLocalGameMode` (match setup), UI | fixed |
| `EHCharacterDamageableComponent.OnCharacterWasHit` | **`EHGuraTrident` (line 159), `EHInaPortal` (line 77)** | **dynamic** |
| `EHHitboxComponent.OnHitboxEntered` | `EHAttackComponent` (init) | fixed |
| `EHAttackComponent.OnAttackEvent` | `EHBaseProjectile` (init) | fixed |
| `EHCharacterInputComponent.OnButtonInputPressed` | **`EHGuraTrident` (line 158/209)** | **dynamic** |
| `EHEffectManagerComponent.OnEffectAdded` | AI, `EHAIStateMachine` (init); **`EHDashEffect`** | fixed + **dynamic** |
| `EHEffectManagerComponent.OnEffectRemoved` | AI, training controller (init); **`EHComboEffect`** | fixed + **dynamic** |
| `EHStateMachine.OnIntValueChangedDel` | **`EHClipData` (clip begin/end, `EveryTick` clips)** | **dynamic** |
| `EHStateMachine.OnStateChangedDel` | **`EHKiaraChargeUppercut`, `EHParryStartEffect`** | **dynamic** |
| `EHGameState.OnResetRound` | projectiles, training, delay-based netcode (init) | fixed |
| `EHWorldTimeManager` `FWorldTimerNode.OnTimerEndEvent` (`Action`) | no callers outside the manager found | unused |

Plan:
1. **Fixed subscriptions: stop saving them.** Subscribe once at init and never touch them on load. This also stops rollback from undoing UI/AI/audio subscriptions the simulation doesn't own. Remove the delegate fields from the holders.
2. **Dynamic subscriptions: replace the delegate with a saved listener list.** Add a small type:
   ```csharp
   // Simulation-owned event. Listeners are registered serializables, saved by SimId, so rollback restores
   // exactly who was listening AND in which order (invocation order can matter for determinism).
   public sealed class EHSimEvent<TListener> where TListener : class
   {
       private readonly List<TListener> Listeners = new List<TListener>(4);
       public void Add(TListener l) { if (!Listeners.Contains(l)) Listeners.Add(l); }
       public void Remove(TListener l) => Listeners.Remove(l);
       public int Count => Listeners.Count;
       public TListener this[int i] => Listeners[i];
       public void Write(EHStateWriter w) => w.WriteRefList(Listeners);
       public void Read(EHStateReader r)  => r.ReadRefListInto(Listeners);
   }
   ```
   Each event becomes an interface, e.g. `IStateChangedListener { void OnStateChanged(int StateId); }`, `IEffectAddedListener`, `IEffectRemovedListener`, `IOwnerHitListener`, `IButtonInputListener`. The publisher calls them with a plain `for` loop: no delegate, no allocation, and a fixed order. Keep a separate normal `UnityAction` beside it for fixed and non-simulation listeners (AI, UI, audio).
   *Why not "save a bool and re-subscribe after load":* it works, but re-subscription happens in registration order, not the original subscription order. If two listeners both change state, invocation order changes and so can the result. Saving the list preserves the order exactly.
3. **`EHClipData` → `OnIntValueChangedDel` needs no save at all:** the subscription follows from state (current clip is an `EveryTick` alternating clip). In `EHStateMachine.ReadState`, clear the sim listeners and re-add the current clip if it qualifies. Or simply have the state machine call `CurrentClip.OnPropertyChanged` directly instead of going through an event.
4. **`EHWorldTimeManager`:** it has no gameplay users. Stop saving its delegate array. If timers are needed later, store `(EndFrame, EventId, TargetSimId)` structs instead of `Action`.

---

## 5. Step-by-step migration

Every step ends with: compile, play a Gura/Kiara/Ina session with the editor rollback test on, and confirm 0 failures. Each step is small enough to be its own commit.

### Phase 0: baseline
1. Wrap `SaveGameState` and `LoadGameStateAtFrame` in `ProfilerMarker`s (`Rollback.Save`, `Rollback.Load`). Enable the `DebugSerializedObjectCount()` print. Record N, KB GC Alloc per save, and ms per rollback, in the editor and in a development IL2CPP build. These are the numbers to beat.

   **Baseline (editor, training mode, rollback test on, N = 91):**

   | Marker | Time |
   |---|---|
   | `Rollback.Save` | 0.55 ms each; 4.41 ms per rendered frame for 8 saves (7 replayed + 1) |
   | `Rollback.Load` | 0.67 ms |
   | `Rollback.RollbackAndReplay` | 5.00 ms, of which ~3.9 ms is the 7 replay saves |

   Saving, not simulating, is most of the cost of a rollback. GC Alloc per save: not recorded yet.

### Phase 1: infrastructure (nothing uses it yet)
2. Add `Assets/Scripts/Networking/Rollback/`:
   - `EHStateWriter` / `EHStateReader` (reused classes over `byte[]` + position). Methods for `int`, `uint`, `short`, `ushort`, `long`, `ulong`, `byte`, `bool`, `float` (by bits), `FVector2`, `FVector2Int`, `FRect2D`, `Color`, `WriteRef`/`ReadRef<T>`, ref lists/arrays and int arrays/lists. Enums are cast to `int`/`byte` at the call site (no boxing). There is no generic blittable-struct writer on purpose: padding bytes would make checksums differ. The buffer grows by doubling and is never shrunk.
   - Editor-only guards: `BeginObject(int TypeHash)` / `EndObject()` write a type tag and a byte length. The reader asserts both, so a Write/Read mismatch names the component instead of corrupting everything after it.
   - Editor-only field map: `Write(value, "Velocity")` overloads, with the name recorded under `[Conditional("UNITY_EDITOR")]`. The names are string literals, so nothing is allocated, and the rollback test can still say *which field* differs.
   - `EHStateHash.Compute(byte[], int length)`: FNV-1a or xxHash64.
   - `IRollbackState { void WriteState(EHStateWriter w); void ReadState(EHStateReader r); }`, plus `EHRollbackSettings.GuardsEnabled` / `GetTypeId(Type)`.
3. Add `int SimId` to `ISerializable`, implemented in the base classes and assigned in `EHGameSerializationManager.AddSerializable`. Add `ResolveRef<T>(int id)`. The Unity Test Framework is already in `Packages/manifest.json`, so add an EditMode test that round-trips every writer method.

### Phase 2: the manager supports both paths
4. Give each ring slot a `byte[]`, a `Length`, an `int[] Offsets`, an `ulong Checksum`, and the old `EHStateHolder[]` (only legacy objects fill it).
   - **Save:** for each serializable, if it implements `IRollbackState`, write it into the bytes. Otherwise use the old `SaveStateHolder()` + `Clone()`.
   - **Load:** mirror of save. Bytes are read straight into the live object, with no clone.
   - Hash the bytes after each save.
5. Rollback test: compare the byte hash per migrated object (via `Offsets`) and the reflection checksum per legacy object. On a byte mismatch, use the editor field map to report the field. The test now covers both kinds and stays green as objects move over.

   *As built:* each ring slot owns an `EHStateSnapshot` (`Bytes`, `Length`, `Count`, `Offsets`/`Ends`, `Holders`, `Checksum`, and the editor-only `Fields`). Load seeks to each object's own offset, so one broken `ReadState` can't shift the objects after it. Because slots are reused, `PeekSavedStateAtFrame` returns a live view, and the rollback test keeps `CloneForDebug()` copies of the frames it replays. `TryGetSavedChecksum(frame)` gives the byte checksum of a save, for comparing frames between peers later.

### Phase 3: components with only numbers and flags
6. While migrating, a component may keep its holder as its live storage. `WriteState` writes the holder's fields, and `ReadState` writes into the *same* holder instance. Later the holder fields can become ordinary private fields or a private struct.
7. Migrate in small batches, running the test after each:
   - (a) `EHPhysics2D`, `EHBoxCollider2D`, `EHSceneComponent`/`EHActor` base fields (`Position`, `Scale`, `ZRotation`, `IsActive`, `ActorTimeScale`)
   - (b) `EHMovementComponent`, `EHMovementComponentBase` (`EHChargeCharacterInputComponent` moved to Phase 6: its base class saves a delegate that is subscribed mid-match)
   - (c) `EHLocalGameMode`, `EHPlayerState`, `EHTrainingController`, `EHPlayableCharacter`, `EHGawrGura`, `EHNinomaeIna` (`EHGameState` moved to Phase 6 with the delegate work)
   - (d) `EHDamageableComponent` health

   **Class hierarchies (as built in batch (a)):** `IRollbackState.UsesBinaryState` lets an object stay on the holder path while it can't be fully saved as bytes yet.
   - `EHSceneComponent` returns true only when the object's live state holder type equals `BinaryStateType`. Each class with its own holder type migrates by overriding `BinaryStateType`, `WriteStateFields` and `ReadStateFields` together, each calling `base` first.
   - So `EHActor` going binary moves every actor that uses a plain `ActorStateHolder` (spawnable actors, base projectiles, the fire pillar). `EHPlayableCharacter`, Gura, Ina, the camera, `EHHitFX` and the projectiles with their own holder keep using `SaveStateHolder`/`LoadStateHolder` until they are migrated.
   - `ReadStateFields` only sets fields. Side effects (transform, `SetActive`) are in `ApplyLoadedState`, which runs once after every class in the hierarchy has read its fields, and is shared with the legacy `LoadStateHolder`.
   - Leaf components (`EHPhysics2D`, `EHBoxCollider2D`) just return true.

   Delegate fields in these holders stay as they are until Phase 6. A component whose holder still has delegates keeps them as plain fields that are no longer saved. That is safe only for the *fixed* ones in the table, so leave a component with a dynamic event on the legacy path until Phase 6.

### Phase 4: references as ids
8. Go through each holder's reference fields and sort them into *cache* (stop saving, set at init) and *state* (save with `WriteRef`), as listed in 4.1.
9. Migrate the `EHEffect` base (`ReadyToRemove`, `FramesPassed`, `DurationFrames`, `StackCount`), then the effects without dynamic events:
   - `EHHitFreezeEffect`, `EHHitstunEffect`, `EHKnockbackEffect`, `EHCameraShakeEffect`
   - `EHTridentHoldEffect`, `EHInaTentacleEffect`, `EHKiaraSuperFireBreath`
   - `EHSuperAttackEffect`, `EHSpecialEffect`, using the asset table or recomputing for `Sprite`
10. Projectiles: `EHKiaraFireBall`, `EHTako`, `EHHitFX`. `EHGuraTrident` and `EHInaPortal` wait for Phase 6 because of their dynamic subscriptions.

### Phase 5: collections
11. `EHPhysicsManager`: HashSet → List. Then `EHPhysicsManager`, `EHHitboxManager`, `EHHitboxComponent` (list part), `EHEffectManagerComponent.ActiveEffects` as ref lists. `EHNinomaeIna` portal/tako arrays written in place.
12. `EHStateMachine`: properties as sorted pairs or an indexed array, `FBufferedInput` → struct, clip indices/frames, `LastPlayedAnimationHash/Time`. `EHAnimator`: decide whether `BufferedButtonInputs`/`AnimatorPropertyStateList` are still gameplay state now that the Animator is visual-only for events. Save them as lists if yes, drop them if no.

### Phase 6: delegates
*Status:* the migration part is in. `EHDashEffect`, `EHKiaraChargeUppercut`, `EHParryStartEffect`, `EHGuraTrident`, `EHInaPortal`, `EHAttackComponent`, `EHDamageableComponent`, `EHCharacterDamageableComponent`, `EHCharacterInputComponent`, `EHChargeCharacterInputComponent`, `EHGameState` and `EHWorldTimeManager` save as bytes, using `WriteEvent` for their delegates.
- `EHAttackComponent` now also saves its hit data once `SetDefaultHitData` has changed it (Ina's portals and takos, Gura's trident). The holder never saved it, so a rollback kept the newer hit data.
- `EHWorldTimeManager` saves nothing, because `SetTimedEvent` is unfinished and never adds a timer. It logs an error if that changes.
- Still on the holder path: `EHFollowCamera`, `EHSpawnPoolManager` and the HUD (`EHHealthBar`, `EHPlayerMeter`, `EHSlider`), all Phase 7.

*Update from Phase 5:* `WriteEvent` already rolls delegates back locally. `EHSimEvent` below is only needed to send snapshots between machines, so step 13's conversions can wait until then. The components listed in steps 13 and 14 can be migrated first.

13. Add `EHSimEvent<T>` and the listener interfaces. Convert the dynamic events one at a time, each a commit with a test run:
    - `OnStateChanged`: Kiara uppercut, parry
    - `OnEffectAdded`: dash
    - `OnEffectRemoved`: combo
    - `OnCharacterWasHit` (owner hit): trident, portal
    - `OnButtonInputPressed`: trident
    - `OnIntValueChangedDel`: derived from the current clip

    Then migrate `EHGuraTrident`, `EHInaPortal`, `EHDashEffect`, `EHComboEffect`, `EHKiaraChargeUppercut`, `EHParryStartEffect`.
14. Remove the fixed delegates from every holder (`EHGameState.OnResetRound`, damageable events, hitbox/attack/input events). Fixed listeners stay plain `UnityAction` fields that are never saved.

### Phase 7: spawn pool, UI, cleanup
*Status:* done (steps 15 to 17). Everything saves as bytes and the holder path is gone.
- **Spawn pool:** each prefab's free list is saved as a list of SimIds, oldest first. This replaces step 15's idea of rebuilding from active flags: effects have no active flag, and the saved list keeps the exact hand-out order.
- **Camera and HUD:** saved like any other component. The HUD is still `IRollbackTestIgnored`, so the rollback test doesn't report it, but its bytes are part of `Checksum`. Exclude the HUD before comparing checksums between machines (Phase 8).
- **Interface:** `ISerializable` now has `WriteState`/`ReadState`. Removed: `IRollbackState`, `UsesBinaryState`, `EHStateHolder`, `SaveStateHolder`/`LoadStateHolder` and `EHStateChecksum`. `BinaryStateType` is now `SavedStateType`: in the editor and development builds, a class with its own state holder that doesn't override it logs an error when it is created.
- The `...StateHolder` classes that remain are plain groups of live fields. They are never cloned.
- `EHAnimator` (obsolete, only on the YukariArrow test prefab) is no longer saved.

15. Spawn pool: indexed pools, an array-backed queue, free lists rebuilt from `IsActive` in `OnAllStatesLoaded`, and nothing written to the snapshot.
16. UI/camera (`EHHealthBar`, `EHPlayerMeter`, `EHSlider`, `EHFollowCamera`): preferably make them read simulation state each frame and stop saving them. Otherwise migrate them like any other component.
17. When no legacy serializables remain, delete the legacy path: `EHStateHolder.Clone`/`CopyCollections`, `SaveStateHolder`/`LoadStateHolder` on `ISerializable`, the holder array in the slot, and the reflection checksum from the hot path (keep it as an optional editor drill-down, or delete it).
18. Optional: a Roslyn source generator that emits `WriteState`/`ReadState` from fields marked `[RollbackState]`, removing the hand-kept field order.

### Phase 8: online use
*Also needed:* delegates and assets are saved as references on this machine (`WriteEvent`/`WriteAsset`), so snapshots can't be sent to another machine yet (see `EHSimEvent` in Phase 6).

19. Peers exchange `(Frame, Checksum)` for confirmed frames to detect desyncs. The snapshot bytes can later be sent for a resync or a spectator join.

**Done when:** `Rollback.Save`/`Rollback.Load` show 0 B GC Alloc in the Profiler, no `EHStateHolder` is left (done), and long rollback-test sessions with all three characters pass on the byte checksum alone.

---

## 6. Deferred optimizations (after the migration)

Measured with the cost report (EHCheatComponent "Rollback Cost Report"), in the editor, 2026-12-09:
- **`EHStateMachine` load is ~45% of every load** (~194 of 417 µs, ~9 state machines). It is not copying: `LoadStateHolder` re-evaluates the Unity Animator at the saved clip and time, because animation curves still write gameplay fields. Options: skip inactive objects, skip when clip and time are unchanged, and long term move the curve-driven fields into the state machine.
- **Other load costs are Unity side effects** (`SetActive`, transform, UI) in `EHHitFX`, `EHFollowCamera`, `EHNinomaeIna`, `EHSpecialEffect` and `EHSlider`. These could be skipped when the value didn't change.
- **The byte path costs more than `MemberwiseClone` in the editor** (Mono call overhead, the debug guard, the field-name log). Accepted, since builds are IL2CPP with array bounds checks off in the writer, reader and hash.

## 7. Notes and caveats
- The allocation figures above are estimates from reading the code (holder sizes and collection copies, with the measured N = 91). To get the real numbers, read the **GC Alloc** column of the `Rollback.Save` / `Rollback.Load` profiler markers (added in Phase 0) in the Unity Profiler, and in a development IL2CPP build.
- Float determinism across machines (`FVector2` is `float`) is a separate topic from saving. The byte checksum is what will *reveal* any cross-machine divergence.
- Keep the field order in `WriteState`/`ReadState` identical. In editor builds, write a per-serializable type id + byte length and assert on read, so a mismatch reports the component by name instead of corrupting the state of every object after it.

---

## 8. Baked animation data instead of the Unity Animator (design)

### 8.1 Why
`EHStateMachine` already runs its own states, transitions and clip timing. It uses the Unity Animator only to *sample* clips: `Anim.Play(hash, 0, normalizedTime); Anim.Update(0)` once per tick, and once more in `ReadState` after every rollback load. That load-time sampling is ~45% of every rollback load (section 6), and it is only there because clip curves write values that matter: hitbox/hurtbox active flags and bounds, the sprite, and gameplay fields. If those values come from a table indexed by (clip, frame), a load costs one table lookup per animated property, and the Animator isn't used at all during a match.

### 8.2 What the clips animate (all 258 clips, all characters)
| Target | Properties | Notes |
|---|---|---|
| GameObject | `m_IsActive` | hitboxes, hurtboxes, grab box, alt sprites |
| Transform | `m_LocalPosition`, `m_LocalScale`, `localEulerAngles` | box bounds (`EHBoxCollider2D.UpdateColliderSize` reads `localScale`), `LaunchPivot` |
| SpriteRenderer | `m_Sprite` (object reference curve), `m_SortingOrder`, `m_Color`, `m_FlipX`, `m_Size` | |
| `EHMovementComponent` | `AnimHorizontalSpeed`, `AnimMovementState`, `AnimCanChangeDirections` | |
| `EHCharacterDamageableComponent` | `AnimCanBlock`, `AnimOverheadInvulnerable` | |
| `EHKiaraDamageComponent` | `AnimIsParryActive` | |
| `EHBoxCollider2D` | `ColliderSize.Y`, `AnimLayer` | not saved in its `WriteState`: today only the Animator re-evaluation restores them after a load |
| `EHPhysics2D` | `UseGravity` | |

All clips are 60 samples/s. Only 2 clips have animation events, and those already moved to `EHStateMachine.ClipEvents`. (Later reversed, see 8.3a: events now live on the clips and are baked.)

**Write Defaults is on** for every state in every controller. So on each evaluation the Animator writes *every* property that *any* clip of that controller animates. A property the current clip doesn't animate goes back to its default (its value when the Animator bound, which is the prefab value). The baked data has to copy this, or a hitbox switched on by one move would stay on in the next one.

### 8.3 Authoring stays the same
Clips are still made and edited in Unity's Animation window, and the controller still lists the states. The only new step is the bake, and it runs on its own.

### 8.3a Animation events live on the clips
Events are authored as ordinary Unity animation events in the Animation window. The bake copies them into `EHBakedAnimationSet.Events` (frame = round(time × 60); looping clips fire every loop) and `EHStateMachine` fires them inside the game tick, from `EHClipData.TickClipTime`, on every component of the actor that has the method (the same rule Unity uses). Methods are bound to delegates once in `Awake` (`EHAnimationEventBinder`). Unity never fires them: match prefabs have no Animator, and the preview and validation Animators have `fireEvents` off.

Rollback: a method marked `[EHCosmeticEvent]` (sound, effects, camera shake) is skipped while `EHLocalGameMode.IsResimulatingFrame`. Anything that changes game state (spawning, despawning, velocity, triggers) must not have it.

The bake reports an event past the last frame of a non-looping clip (frame FrameCount itself is valid: exit-time states play it), and `Bake All Animation Sets` reports events no component of the actor receives.

The old per-prefab `EHStateMachine.ClipEvents` list no longer plays. `ProjectHolo > Animation > Move State Machine Events To Clips` (with a Preview) moves it onto the clips, clears it and rebakes.

### 8.4 The bake (editor only)
Input: an `AnimatorController`, the same one the character's Animator uses. Output: an `EHBakedAnimationSet` ScriptableObject saved next to it (`<Controller>_Baked.asset`).

1. **Channels.** Take the union of bindings over `controller.animationClips`, the same set the Animator binds. Group them into channels, one per target object and property: `(path, Transform, LocalPosition)` holds x, y and z together, `(path, SpriteRenderer, Sprite)`, `(path, EHMovementComponent, AnimHorizontalSpeed)`, and so on. A value is a `Vector4`, so position, scale, euler angles, color and size each fit in one channel.
2. **States.** For every state in layer 0 (sub-state machines included), the key is `Animator.StringToHash(state.name)`, the same hash `EHClipData` passes to `Anim.Play`, and the clip is `state.motion`.
3. **Frames.** The runtime asks for frame `f = CurrentTime` of a clip that is `ClipFrames = round(length * 60)` frames long. The bake samples each clip once per frame, `f = 0..ClipFrames`, at `t = f / ClipFrames * length`, the time the Animator would sample. Float curves use `AnimationCurve.Evaluate`. Object reference curves (sprites) use the last key at or before `t`. Bools are `value > 0.5`. Int and enum fields (`AnimMovementState`, `AnimLayer`) are discrete curves that store the int's bits reinterpreted as a float (2 is stored as `3e-45`), so the bake decodes them with `BitConverter.SingleToInt32Bits`, as the Animator does. `t` is computed in float exactly as the Animator gets it, with no snapping to keys. Float rounding often puts `t` a hair before a key authored on frame N (frame 5 of a 51-frame clip samples 0.083333328 s, and the key is at 0.083333336 s), so the Animator shows that key from frame N+1. The baked data has to do the same, because the frame data was tuned against it.
4. **Defaults.** For a channel the clip doesn't animate, or a component the clip leaves out (for example x and y animated but not z), the bake stores NaN, which means "default". At runtime the default is the target's value captured in `Awake`, before anything is applied. That is the same moment and value the Animator captures as its default.
5. **Step keys.** Per clip and channel, store only the frames where the value changes: `(frame, value)` pairs in one flat array per set, plus a `(channel, firstKey, keyCount)` range per clip channel. A typical move then needs a few dozen keys, not 60 frames × every channel.
6. **Sprites** are stored once in a `Sprite[]` table, and the key value is the index.

When to bake: an `AssetPostprocessor` rebakes every set whose controller uses a clip or controller that was just imported or changed, and a menu item **ProjectHolo ▸ Animation ▸ Bake All Animation Sets** rebakes everything. The bake is deterministic (same input gives the same asset), so a rebake with no changes doesn't produce a diff.

### 8.5 Runtime
- `EHStateMachine` gets a `BakedAnimations` reference (`EHBakedAnimationSet`) and a `UseBakedAnimations` toggle. When the toggle is off or no set is assigned, the Animator path runs exactly as today. That keeps the prototype per character, and per projectile, since projectiles have their own state machines.
- `Awake` resolves every channel once, into an applier: the `Transform`, `GameObject`, `SpriteRenderer` or component at `path`, plus the property. Gameplay fields are set through a small interface, `IEHAnimatedFields.SetAnimatedField(int fieldHash, float value)`, implemented by the five components above. That means no reflection and no boxing at runtime. The bake reports any field it can't map as an error. Defaults are captured here too.
- `PlayAnimatorAt(hash, normalizedTime)` becomes `ApplyAnimationFrame(hash, frame)`. For each channel the clip uses, it finds the value at `frame` (a binary search over that clip channel's keys, or a running cursor), substitutes defaults for NaN, and writes it. Channels the clip doesn't use get their default. Like Write Defaults, every bound channel is written on every apply.
  - Frame mapping copies the Animator: looping clips use `frame % ClipFrames`, non-looping clips clamp to `ClipFrames`.
- **After a rollback load**, `ReadState` applies only the saved `(LastPlayedAnimationHash, LastPlayedFrame)`: one lookup and one write per channel. The Animator isn't touched. The save keeps its layout and gains one int (`LastPlayedFrame`), written on both paths.
- Ordering doesn't change: `EHMovementComponent.OnAllStatesLoaded` still applies its saved `Anim*` values after every `ReadState`.

### 8.6 Checking it matches the Animator
An editor-only debug flag on `EHStateMachine`, **Validate Baked Against Animator** (`DebugValidateBakedAnimations`), drives the character with the Animator and only computes the baked frame, without writing it, then compares the two. The first mismatches are logged with the clip, frame, path and property. Writing both would switch hitboxes off and on within one tick whenever they disagree. `EHHitboxComponent` clears the opponents it already hit when its last hitbox turns off, which caused double hits and rollback test failures. Looping clips are evaluated at the wrapped time the bake uses. The Animator wraps unwrapped time with float rounding that moves keys by a frame on some loops, while every baked loop is the same as the first.

### 8.7 Expected result
- Load cost of `EHStateMachine`: from Animator sampling (~20 µs per state machine in the editor) to roughly 1–3 µs (about 20–60 small writes).
- Tick cost drops by the same amount, since `Anim.Update(0)` also runs every tick.
- Memory: a few tens of KB per character.

### 8.8 Prototype scope and rollout
1. Gura only: bake `GuraAnimatorController2` and turn the toggle on for `CharacterGawrGura`. Her projectiles and the other characters stay on the Animator.
2. Check that she plays the same in training mode, with the validate flag on. Run the local rollback test (`EHCheatComponent` "Rollback Test") and compare the "Rollback Cost Report" before and after.
3. Then turn it on for Ina, Kiara and the projectiles. Once every state machine is baked, the Animator component can be removed from match prefabs, and `ColliderSize`/`AnimLayer` no longer need the load-time re-evaluation.

### 8.9 Not covered
- Blend trees, layers above 0, state speed and cycle offset: none of them are used by the match controllers (bake reports an error if it finds one).
- Root motion: not used.
- Menu and UI Animators: not part of the rollback simulation and left as they are.

### 8.10 Prototype status (branch `baked-animation`)
Built, compiles, not yet run in Unity.
- Runtime: `EHBakedAnimationSet` (the data), `EHBakedAnimationPlayer` (resolves channels, captures defaults, applies a frame), `IEHAnimatedFields` on `EHMovementComponent`, `EHCharacterDamageableComponent` (+ `EHKiaraDamageComponent`), `EHBoxCollider2D` and `EHPhysics2D`. `EHStateMachine` has `UseBakedAnimations`, `BakedAnimations` and the editor-only `DebugValidateBakedAnimations`, and saves `LastPlayedFrame`.
- Editor: `EHAnimationBaker` (**ProjectHolo ▸ Animation ▸ Bake All Animation Sets**, or right-click a controller ▸ **ProjectHolo ▸ Bake Animation Set**) and `EHAnimationBakePostprocessor` (rebakes when a clip or controller is imported).
- Besides the curves, one piece of gameplay read the Animator itself: `EHAttackComponent` looked up hit data (hitstun, knockback) from `Animator.GetCurrentAnimatorStateInfo`. It now uses `EHStateMachine.GetCurrentAnimationState`, the hash and normalized time last applied, on both paths. The validate flag can't catch a read like this, because it only compares written values.
- `CharacterGawrGura.prefab` has `UseBakedAnimations` on. Its set isn't baked yet: until **Bake All Animation Sets** runs, Gura logs a warning and uses the Animator.

To test:
1. Run **Bake All Animation Sets**. It creates `GuraAnimatorController2_Baked.asset` and assigns it in `CharacterGawrGura.prefab`. The log lists states, channels and keys, plus an error for any binding it can't bake.
2. Training mode with Gura, with **Debug Validate Baked Animations** ticked on her `EHStateMachine`: play through her moves and watch for "Baked animation mismatch" warnings (capped at 100).
3. `EHCheatComponent` "Rollback Test", then "Rollback Cost Report" with the validate flag off, compared with a run with `UseBakedAnimations` off.

**Rollback test failure (2026-12-12), cause found:** it failed with baked animation and the validate flag both on, during Gura's crouching medium. The old validator evaluated the Animator and then wrote the baked frame over it. Where they disagreed about a hitbox on a frame boundary, the hitbox switched off and on in one tick and cleared `AttackedHitboxComponents`, so the attack could hit again. The validator now has no side effects (8.6). Confirmed: the Rollback Test passes with baked on and validate off.

**Ina and Kiara (2026-12-12):** `UseBakedAnimations` is on in `CharacterIna.prefab` and `CharacterKiara.prefab` (bake with **Bake All Animation Sets**). Script channels are now keyed by the class that declares the field and match subclasses: ten of Kiara's clips bind `AnimCanBlock` through `EHCharacterDamageableComponent`, but her prefab has `EHKiaraDamageComponent`. Check her block and crouch states with the validate flag, because it's unknown whether the Unity Animator applied those base-class bindings. Already broken before this change: Ina's `GrabBreak` state plays clip `Ina_GrabBreak`, but `EHClipData` asks for a state named after the clip, which neither the Animator nor the baked set has. It logs a warning and keeps the current pose on both paths. Fixed by renaming that Animator state to `Ina_GrabBreak`. The game-side `GrabBreak` state keeps its name.

Projectiles and hit FX: `VisualFX`, `GreatSakamata`, `InaPortal`, `InaTentacle`, `KiaraFireBall`, `KiaraFireBallEX`, `KiaraFirePillar` and `Tako` run on `EHStateMachine` too, so they use the same toggle and bake with no code changes. Their clips only animate GameObject, Transform and SpriteRenderer properties, and every state is named after its clip. `GreatSakamata`'s `Water` child has its own Animator that the state machine does not drive; it is left as it was.

Measured with the Rollback Cost Report (editor, training, Gura vs Ina with projectiles, 2000 saves / 250 loads, same build with `UseBakedAnimations` switched on and off): `EHStateMachine` load went from 177.6 us (12 objects, Animator) to 59.1 us (13 objects, baked), about 14.8 to 4.5 us per state machine. Total per load went from 307.3 us to 191.4 us. Save cost is unchanged (8.7 vs 8.8 us). The normal per-tick animation update also stops evaluating the Animator, which this report does not measure.

**Animator removed:** match prefabs no longer have an Animator. `UseBakedAnimations` and the Animator fallback are gone: `EHStateMachine` always plays its baked set and logs an error when none is assigned. The controller is an editor-only `AnimationController` field that the baker reads. Prefab mode adds a temporary, never-saved Animator so the Animation window can edit clips (`EHAnimationPreviewAnimator`), and the validate flag adds one at runtime. The bake warns when a state's name differs from its clip's name. How to author animation from now on: `AnimationWorkflow.md`.
