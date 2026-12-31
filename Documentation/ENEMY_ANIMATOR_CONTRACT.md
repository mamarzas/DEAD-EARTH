# Enemy Animator Contract

The optional animation bridge is owned by `FieldActor`. The Animator is presentation-only; `EnemyCombatBrain` and its NavMeshAgent remain authoritative for movement, perception, combat timing and tactical decisions.

## Optional parameters

| Name | Type | Meaning |
|---|---|---|
| Speed | Float | Normalized gait speed (0–1) |
| Direction | Float | Local planar travel direction in degrees |
| AimYaw | Float | Signed local target yaw (−180° to +180°) |
| Crouch | Bool | Stalk/low-cover intent |
| Fire | Trigger | Set once from the existing Brain.Shot event |
| Dead | Bool | Terminal actor state |
| TurnRate | Float | Signed yaw rate in degrees/second |
| HitX, HitY | Float | Local planar incoming-hit direction |
| Suppression | Float | Bounded suppression intensity |
| InjuryLeg, InjuryArm | Float | 0 or 1 |

Missing parameters are ignored. Parameter hashes and typed masks are cached when the controller changes; Animator.parameters is not scanned per frame. AimPitch and FootPlant are excluded because the runtime has no authoritative signals for them.

## Optional states and fallback order

Look, Walk, Aim, Listen, Search, Stalk, Low, Hit, Fall, Fire, Run, Strafe, Reload, Land, Pickup, Use, Swap, Interact, Crouch and Idle may be authored.

1. Dead → Fall → Idle.
2. Suppressed or hit window → Hit → Idle.
3. Windup while nearly stationary → Aim → Idle.
4. Fire → Aim → Idle; the Fire Trigger is emitted by the shot event, and a Fire state is used only when no Fire trigger is authored.
5. Covered and not peeking → Stalk while moving, otherwise Low.
6. Search → Search → Listen → Idle → Walk.
7. Suspicious/Investigating while stationary → Listen → Search → Idle.
8. Moving → requested gait → Walk → Idle.
9. Routine pause → authored routine animation → Look → Idle.
10. Otherwise → Look → Idle → Walk.

Missing Animator/controller/state/parameter cannot alter AI behavior. Beyond 28m the bridge may set CullUpdateTransforms; perception, squad and NavMesh cadence remain unchanged. ZombieWalkAnimatorDriver yields when EnemyCombatBrain exists on the same GameObject. Legacy Animation fallback remains available.
