# Godot ECS

A lightweight Entity Component System (ECS) framework for **Godot 4** with **C#**. It provides core utilities (object pooling, reactive node tracking, raycasting helpers) and a set of ready-to-use components (velocity, height, weight, model handling, collision-shape auto-scaling, animation blending, and a pooled finite state machine).

## Features

- **Node-based components** — every component is a regular Godot `Node` (or `Node3D` / `CollisionShape3D` / `AnimationPlayer`) marked with `[GlobalClass]`, so it can be added and configured directly in the Godot editor inspector.
- **Reactive sibling & child tracking** — `TrackSiblings<T>()` and `TrackChildren<T>()` extension methods let any node react to related components entering or leaving the scene tree, enabling fully decoupled, composition-based entity design.
- **Object pooling** — `ElementsPool` provides a static, type-keyed pool to reuse node instances (e.g. states) and avoid repeated heap allocations at runtime.
- **Pooled finite state machine** — `StateMachine` + `State<TStateParams>` implement a queued, pooled FSM that transitions between states each physics frame, with support for forced transitions and typed parameter structs.
- **Physics-ready Velocity component** — applies translation (with gravity) and rotation on a `CharacterBody3D` every physics frame, with inspector-editable max speeds and programmatic `Accelerate` / `Decelerate` API.
- **Auto-scaling collision shapes & animation blending** — components that automatically adjust collision shape dimensions and model transforms based on the entity's `Height` component.
- **FBX armature fix script** — a GDScript `EditorScenePostImport` tool that flattens the extra `Armature` node Blender's FBX exporter creates, preventing broken `AnimationPlayer` track paths.
- **CI/CD** — GitHub Actions workflow that builds, tests, and publishes releases as downloadable `addons/ECS` artifacts on every semver tag push.

## Installation

1. Go to the [Releases](https://github.com/agusmgarcia/godot-ecs/releases) page.
2. Download the artifact from the latest release.
3. Extract the `addons/ECS` folder into your Godot project's `addons/` directory.

## Components

### Main

A marker `Node` that identifies the player-controlled entity. Attach it to distinguish the "main" entity from NPCs or other actors.

### Height

Stores the entity's height in metres via an inspector-editable `[Export]` property. Other components (`ModelSwitcher`, `AutoTransformCollisionShape3D`) react to it automatically through sibling tracking.

- `Value` — can be changed at runtime; dependant components update immediately.
- `ValueChanged` event — raised whenever `Value` is changed, carrying the new height in metres.

### Weight

Stores the entity's weight in kilograms as an inspector-editable `[Export]` property.

- `Value` — can be changed at runtime.
- `ValueChanged` event — raised whenever `Value` is changed, carrying the new weight in kilograms.

### Velocity

Drives `CharacterBody3D` translation and rotation each physics frame. Provides:

- `MaxSpeed` / `MaxAngularSpeed` / `GravityMaxSpeed` — inspector-editable limits.
- `Accelerate(direction, acceleration, angularAcceleration, rotationDirection?, maxSpeed, maxAngularSpeed)` — apply an acceleration impulse; the optional `rotationDirection` controls the facing direction independently from movement (defaults to `direction` when omitted).
- `Decelerate(deceleration, angularAcceleration, rotationDirection, maxAngularSpeed)` — apply a deceleration impulse while rotating the owner toward `rotationDirection`.
- Built-in gravity that applies velocity in the direction of `ProjectSettings` `physics/3d/default_gravity_vector` when the character is not on the floor.
- Respects `CharacterBody3D` axis lock settings for rotation.

### ModelSwitcher

A `Node3D` that manages swappable 3D model children, keeping exactly one visible at a time. It:

- Fires a `ModelChanged` event whenever the active model switches.
- Auto-adjusts its vertical position and scale using a sibling `Height` component.
- Derives model type keys from child node names (strips the `"Model"` suffix by default; override `GetModelType` for custom logic).
- `ModelType` — can be changed at runtime to switch the active model programmatically.

### CameraLure

A `Node3D` marker that attracts the active camera to its position and rotation for a configurable duration before releasing it back to its origin. It:

- `Duration` — inspector-editable time in seconds for the camera to travel to and from this lure's transform.
- `DurationChanged` event — raised whenever `Duration` is changed, carrying the new value.

Pair with `CamerasFollowerSystem` to drive cameras automatically.

### AutoTransformCollisionShape3D

A `CollisionShape3D` that automatically scales its `CapsuleShape3D` or `CylinderShape3D` to match a sibling `Height` component. Height and radius are scaled proportionally from their initial values.

### AutoTransformAnimationPlayer

An `AnimationPlayer` that smoothly blends a sibling `ModelSwitcher`'s active model position and rotation when animations start/finish. Override `GetTargetPosition` and `GetTargetRotation` to define per-animation offsets.

- `Duration` — time in seconds for the blend; can be changed at runtime.
- `DurationChanged` event — raised whenever `Duration` is changed, carrying the new value.

### StateMachine

A pooled finite state machine implemented as a `Node`. It:

- Manages a single active `State` child.
- Queues transitions and flushes them each physics frame.
- Pools removed states via `ElementsPool` to avoid allocations.
- When transitioning to the same state type, copies new params without a full remove/add cycle.
- `SetState<TNewState, TStateParams>(stateParams)` — transitions to a new state; if the current state's `_ReadyToTransition(nextState)` returns `false`, the pending state is discarded.

### State / State\<TStateParams\>

- `State` — abstract base `Node` for FSM states. Override `_ReadyToTransition(State nextState)` to block transitions; receives the incoming state as an argument. Sets `Owner` on enter and clears it on exit.
- `State<TStateParams>` — generic subclass that stores a typed `StateParams` struct, automatically copied on each transition.

## Dialogue Components

### Dialogue

Abstract base `Node` component that manages an active dialogue session between an initiator and a set of targets. Subclass this to handle different dialogue flows. Key members:

- `Id` — unique string identifier for this dialogue session, used for completion tracking.
- `Resource` — the `.dialogue` resource file driving the conversation.
- `Initiator` — the `IDialogable` node that started the conversation.
- `Targets` — the collection of `IDialogable` nodes being spoken to.
- `CurrentLine` — the most recently emitted `Dialogue.Line?`; `null` signals the conversation has ended.
- `PassedTags` — read-only collection of all cue tags encountered so far.
- `LineChanged` event — raised every time `CurrentLine` changes (including start and end).
- `TagPassed` event — raised whenever a cue tag is encountered during playback.
- `Dialogue.Line` record — holds `Speaker` (`IDialogable`), `Listeners` (`IReadOnlyCollection<IDialogable>`), and `Text` (`string`) for the current line.

### DialogueManagerDialogue

Abstract subclass of `Dialogue` for conversations driven by the **DialogueManager** addon. Automatically registers/unregisters each participant as a state context in the addon and routes cue events from the addon's global signal to the active dialogue resource. Override `OnPassedCue(tag)` to add custom cue handling.

### InteractiveDialogue

Concrete subclass of `DialogueManagerDialogue` that shows the DialogueManager balloon UI and requires player input to advance lines. Use when any participant (`Initiator` or a node in `Targets`) is the main (player-controlled) entity.

### NonInteractiveDialogue

Concrete subclass of `DialogueManagerDialogue` that auto-advances dialogue lines on a timed delay (proportional to the line's text length plus a small random offset), requiring no player input. Use for NPC-to-NPC conversations.

## Interfaces

### IDialogable

A contract for nodes that can participate in a dialogue session. Implement this on any entity that can speak, listen, or idle during a conversation. Required members:

- `Name` — the node's `StringName`, used to match dialogue lines to speakers.
- `SceneFilePath` — the path to the node's scene file, used to resolve `.dialogue` resource paths.
- `Main` — `true` if this node is the player-controlled entity; drives whether an `InteractiveDialogue` or `NonInteractiveDialogue` is started.
- `Portrait` — optional `Texture2D` shown in the dialogue balloon UI.
- `Idle()` — called when the dialogue ends; transition back to the default animation.
- `Talk(dialogue)` — called when this node is the current speaker; play a talking animation.
- `Listen(dialogue)` — called when this node is listening; play a listening animation.

## Systems

### CamerasFollowerSystem

A `[GlobalClass]` `Node` system that pairs each active `Camera3D` sibling with an available `CameraLure` sibling and smoothly drives the camera to the lure's transform and back. It:

- Tracks sibling `Camera3D` and `CameraLure` nodes reactively.
- Each physics frame, pairs any unassigned current camera with the first available unassigned `CameraLure`.
- Drives a smooth lerp/slerp transition to the lure's position and rotation, then returns the camera to its origin when the lure leaves the tree.
- Internally manages a `CameraFollower` child node per active pair; no external setup required beyond adding a `CameraLure` as a sibling.

### DialogueSystem

An abstract scene-level `Node` that creates and routes conversations between `IDialogable` nodes. Subclass it and implement `ResolveDialogueId` to control which dialogue resource to load. Key members:

- `Dialogues` — read-only collection of all currently active `Dialogue` nodes.
- `CompletedDialogues` — identifiers of dialogues that ended naturally (not interrupted).
- `PassedTags` — tags passed per dialogue ID across all completed or active sessions.
- `DialogueStarted` / `DialogueEnded` events — fired when a `Dialogue` node is added or removed.
- `StartDialogue(initiator, targets)` — resolves the dialogue ID, path, resource, and dialogue type, then adds the resulting `Dialogue` node as a child.
- `ResolveDialogueId(initiator, targets, selected)` *(abstract)* — return the dialogue ID string or `null` to abort.
- `ResolvePath(...)` *(virtual)* — returns the `.dialogue` file path; defaults to `<selected.SceneFilePath dir>/dialogues/<id>.dialogue`.
- `ResolveDialogue(...)` *(virtual)* — creates an `InteractiveDialogue` when a main entity is involved, otherwise a `NonInteractiveDialogue`.

### TimeSystem

A `[Tool]` `Node` that maintains an in-game clock and advances it every `_Process` frame. It provides:

- `Time` — the current time in seconds from midnight (0–86399), wrapping automatically at the day boundary. Can be set at runtime to jump to any time of day.
- `Scale` — a multiplier controlling how fast in-game time passes relative to real time (e.g. `3600` = one real second equals one in-game hour).
- `TimeChanged` — event raised every physics frame with the new time value after it changes.
- `ForwardToTime(hours, minutes, speed)` — fast-forwards the clock to a specific time of day at a custom speed, then resumes normal flow.

### DayNightSystem

A `[Tool]` `Node` that drives a sibling `DirectionalLight3D` and `WorldEnvironment`'s `ProceduralSkyMaterial` through four configurable time-of-day phases, reacting to a sibling `TimeSystem`'s `TimeChanged` event. Each phase (Sunrise, Day, Sunset, Night) exposes inspector-editable properties for the transition start time, sky horizon colour, sun/moon light colour, and light energy. Transitions between phases use a skewed lerp for a more natural-looking sky progression.

## Utilities

### ElementsPool

A static, type-keyed object pool (`Dictionary<Type, Stack<object>>`). Used by `StateMachine` to recycle `State` instances.

```csharp
var state = ElementsPool.GetOrCreate<MyState>(); // reuse or new
ElementsPool.Set(state);                         // return to pool
```

### NodeExtensions

Extension methods for `Godot.Node`:

- **`TrackSiblings<T>(onTracked, onUntracked, ...)`** — reactively subscribe to sibling nodes of type `T` entering/leaving the owner's subtree.
- **`TrackChildren<T>(onTracked, onUntracked, ...)`** — same but for child nodes of the calling node.
- **`IntersectRay(to, collisionMask, collideWithAreas, excludeList)`** — casts a 3D physics ray from the node's global position and returns the first hit as an `IntersectRayResult` record (collider, normal, position), or `null`.

Options for tracking: `name` filter, `direct` children only, `unique` (throw if more than one match).

## Scripts

### fix_armature_hierarchy.gd

A `@tool` `EditorScenePostImport` script that removes the extra `Armature` node Blender's FBX exporter wraps around skeletons. This flattens the hierarchy from `Scene / Armature / Skeleton3D / ...` to `Scene / Skeleton3D / ...`, preserving the `Armature` transform and preventing broken `AnimationPlayer` track paths.

**Usage:**

1. Select the imported `.fbx` file in the FileSystem dock.
2. In the Import dock, set **Import Script** to this file.
3. Click **Reimport**.

## Author

**Agus Garcia**

## License

This project does not currently include a license file. All rights are reserved by the author unless otherwise specified.
