# Animation workflow

How to add or change animation for characters, projectiles and effects. For why it works this way, see section 8 of `RollbackStateSaving.md`.

## How animation plays

Match actors have **no Animator component**. Everything that animates in a match (characters, projectiles, hit FX) has an `EHStateMachine`, which plays animation from a **baked animation set**: a table with the value of every animated property on every frame (1/60 s) of every clip. Playing a frame is a table lookup. A rollback can restore any frame exactly, and cheaply.

You still author animation the usual Unity way, with clips in an **Animator Controller**. The controller is only a container: nothing plays it at runtime. Its transitions, parameters and state machine behaviours are ignored. Your own state machine decides what plays: the JSON file and the `EHState` assets.

Each actor has four pieces:

| Piece | What it's for | Where |
|---|---|---|
| Animation clips (`.anim`) | The animation itself | Next to the controller |
| Animator Controller | Lists the clips as states, one state per clip. Only read in the editor | `Assets/Animations/...` |
| State machine JSON + `EHState` assets | What plays when: states, transitions, properties, clip events | `...States/` folders |
| Baked set (`<Controller>_Baked.asset`) | Generated from the controller, then played at runtime | Created next to the controller |

On the prefab, the `EHStateMachine` component links the JSON, the states, the controller (**Animation Controller**, editor only) and the baked set (**Baked Animations**).

## Rules

1. **A state must have the same name as its clip.** `EHClipData` plays a clip by asking for the state with the clip's name. A state named `GrabBreak` holding clip `Ina_GrabBreak` never plays. The bake warns about this.
2. **One state per clip, on the base layer.** Sub-state machines are fine for organising. Extra layers, blend trees, and state speed, cycle offset or mirror aren't baked (the bake logs an error).
3. **Author on the 60 fps grid.** The bake samples once per game frame. A key between two frames shows up on the next frame. Clip length should be a whole number of frames.
4. **Don't put animation events on clips.** Gameplay events go in the state machine's **Clip Events**, which fire inside the game tick, so rollback can replay them. Nothing fires events left on a clip.
5. **No Animator on match prefabs.** The prefab only needs the controller on `EHStateMachine`. Prefab mode adds a temporary one for editing (see below).
6. **Properties a clip doesn't animate go back to their default.** This is like Write Defaults: the default is the value saved on the prefab. A clip that hides a hitbox doesn't need to show it again at the end, because the next clip that doesn't animate it brings back the prefab value.

## What a clip can animate

Bake errors name any property outside this list:

- **GameObject:** active
- **Transform:** local position, local rotation (euler), local scale
- **SpriteRenderer:** sprite, sorting order, color, flip X, size
- **Script fields** on components that implement `IEHAnimatedFields`. Already set up:
  - `EHMovementComponent`: `AnimHorizontalSpeed`, `AnimMovementState`, `AnimCanChangeDirections`
  - `EHCharacterDamageableComponent`: `AnimCanBlock`, `AnimOverheadInvulnerable`
  - `EHKiaraDamageComponent`: also `AnimIsParryActive`
  - `EHBoxCollider2D`: `ColliderSize.X`, `ColliderSize.Y`, `AnimLayer`
  - `EHPhysics2D`: `UseGravity`

### Animating a new script field

1. Add the field and keep it in the component's rollback state as usual.
2. Implement `IEHAnimatedFields` on the component, or extend it. Match on `Animator.StringToHash` of the property name the clip uses, which is the field name, or `Field.X` for a member of a struct:

```csharp
private static readonly int Hash_AnimCanBlock = Animator.StringToHash("AnimCanBlock");

public virtual bool SetAnimatedField(int FieldHash, float Value)
{
    if (FieldHash == Hash_AnimCanBlock) { AnimCanBlock = Value > 0.5f; return true; }
    return false;
}

public virtual bool TryGetAnimatedField(int FieldHash, out float Value)
{
    if (FieldHash == Hash_AnimCanBlock) { Value = AnimCanBlock ? 1 : 0; return true; }
    Value = 0;
    return false;
}
```

3. Bools are 0/1, and ints and enums arrive as whole numbers (use `Mathf.RoundToInt`). A subclass overrides both methods and calls `base` for the fields it doesn't handle, like `EHKiaraDamageComponent` does.
4. Rebake.

## Adding a new character

1. **Prefab:** start from an existing character prefab (copy it or make a variant) so it has the same components: `EHStateMachine`, movement, damage, attack, hitboxes and so on. Swap in the new character's sprites and component classes.
2. **Clips:** make the clips, with names prefixed by the character (`Name_SIdle`, `Name_CAtkMedium`, ...). Clip names have to be unique within one controller, and attack data is looked up by clip name.
3. **Controller:** create an Animator Controller and add one state per clip, with the state named exactly like its clip (dragging a clip into the Animator window does this). Transitions aren't needed.
4. **States:** create the `EHState` assets (Create > StateMachine > ActorState) and the state machine JSON. Name them after the existing characters' to reuse shared states like `GrabBreak`, which `EHStateGrabTech` plays by name on the opponent. Each `EHState`'s Clip Data lists the clips it plays.
5. **EHStateMachine:** assign the JSON, the states and **Animation Controller**. Move gameplay events into **Clip Events**.
6. **Attack data:** add rows to the character's attack table. They're keyed by clip.
7. **Bake:** **ProjectHolo > Animation > Bake All Animation Sets**. It creates `<Controller>_Baked.asset` and assigns it to **Baked Animations**. Read the Console for bake errors and warnings.
8. **Check it** (see *Checking your work*).

## Adding a projectile or effect

Same as a character, just smaller:

1. Make a prefab with the projectile's script (subclass `EHBaseProjectile`), a `SpriteRenderer`, colliders or hitboxes as needed, and an `EHStateMachine`.
2. Create clips, a controller (one state per clip, same names), the `EHState` assets and the JSON. The projectile script drives it through `ActorStateMachine` (`SetTrigger`, `ResetToDefault`, `PlayState`). See `EHKiaraFireBall` or `EHInaPortal`.
3. Assign the JSON, the states and **Animation Controller** on `EHStateMachine`, then run **Bake All Animation Sets**.
4. Projectiles come from the spawn pool and are reused. `ResetToDefault` puts the state machine back on its default state, frame 0.

A projectile that doesn't animate, like Gura's trident, needs no state machine and no controller.

## Editing animation

1. **Open the prefab in prefab mode** (double-click it). Opening it adds a temporary Animator with the state machine's controller. It's hidden from saving and never ends up in the prefab.
2. Select the object and open the **Animation window**. Edit the clips as usual, including preview and recording.
3. Saving a `.anim` or `.controller` **rebakes the sets that use it automatically**. Run **Bake All Animation Sets** yourself after adding a new prefab, changing which controller a prefab uses, or whenever you're unsure. It's quick.

A prefab selected in the Project window without opening it has no Animator, so the Animation window can't edit it there.

## Checking your work

- **Bake output:** the Console after a bake. Anything logged is something the game won't play the way it looks in the editor.
- **Debug Validate Baked Animations** on the `EHStateMachine` (turn it on before entering play mode). The actor is then driven by a temporary Animator playing the controller, and every frame is compared with the baked data. Any difference is logged as `Baked animation mismatch ...`, up to 100 per actor. Use it after adding a character or making big clip changes. Turn it off for rollback tests and cost measurements.
- **Rollback Test** (`EHCheatComponent`): rolls back and replays every few frames and reports anything that comes out different. Opening a menu during the test can cause a false report.
- **Rollback Cost Report** (`EHCheatComponent`, with the Rollback Test running): per-type save and load cost.

## Messages and what they mean

| Message | Cause | Fix |
|---|---|---|
| `state 'X' plays clip 'Y' ... rename the state` (bake) | Rule 1 | Rename the state to the clip's name |
| `no baked state with hash N. Rebake` (runtime) | A clip was played whose state isn't in the set: the bake is out of date, or the state is misnamed | Rebake, and check the bake warnings |
| `two baked states share the hash of 'X'` | Two states with the same name in one controller | Delete the duplicate |
| `no baked animation set is assigned` | The prefab was never baked | Bake All Animation Sets |
| `has no Animation Controller assigned` (bake) | **Animation Controller** is empty on `EHStateMachine` | Assign the controller |
| `animates X.Y ... which can't be baked` | The clip animates a property outside the supported list | Remove the curve, or add support (script fields: `IEHAnimatedFields`) |
| `uses a blend tree` / `speed, cycle offset or mirror` / `layers` | Rule 2 | Make separate clips, or a single base-layer state |
| `has no object at 'path'` (runtime) | A clip animates a child that the prefab doesn't have, because it was renamed or removed | Fix the path in the clip (the Animation window shows it as missing) |

## Known leftovers

- Great Sakamata's `Water` child has its own Animator, which plays on its own and isn't part of rollback. It's harmless for now. To include it, give it a state machine of its own, or move its curves into the main clip with the path `Water`.
- `EHAnimator` (the old Animator-driven component) and Animator state machine behaviours (`EHStateMachineAttack`, `EHStateMachineGrabTech`) are only used by Yukari's arrow or by nothing. They can go once Yukari and Labrys are converted or dropped.
- `Assets/Test/AnimationTestScene.unity` has a state machine with no baked set.
