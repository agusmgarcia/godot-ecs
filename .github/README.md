# Godot ECS

A lightweight Entity Component System (ECS) framework for **Godot 4** with **C#**. It provides core utilities (object pooling, reactive node tracking, raycasting helpers) and a set of ready-to-use components (velocity, height, weight, model handling, collision-shape auto-scaling, animation blending, and a pooled finite state machine).

## Installation

1. Go to the [Releases](https://github.com/agusmgarcia/godot-ecs/releases) page.
2. Download the artifact from the latest release.
3. Extract the `addons/ECS` folder into your Godot project's `addons/` directory.

## Components

### AutoTransformAnimationPlayer

An `AnimationPlayer` that smoothly blends a sibling model's position and rotation whenever an animation starts or finishes.

### AutoTransformCollisionShape3D

A `CollisionShape3D` that automatically scales its capsule or cylinder shape proportionally to match the entity's height.

### CameraLure

A 3D marker that attracts the active camera to its position and rotation for a configurable duration before releasing it back to its origin.

### Dialogue

Abstract base component that manages an active dialogue session between an initiator and a set of targets.

### DialogueManagerDialogue

Abstract subclass of `Dialogue` for conversations driven by the **DialogueManager** addon.

### Height

Stores the entity's height in metres as an inspector-editable value.

### InteractiveDialogue

A `DialogueManagerDialogue` that shows the DialogueManager balloon UI and requires player input to advance lines.

### Main

Marker component that identifies the player-controlled entity.

### ModelSwitcher

Manages swappable 3D model children, keeping exactly one visible at a time and auto-adjusting its position and scale based on the entity's height.

### NonInteractiveDialogue

A `DialogueManagerDialogue` that auto-advances dialogue lines on a timed delay without any player input.

### State / State\<TStateParams\>

Abstract base classes for FSM states. `State<TStateParams>` additionally carries a typed parameter struct that is copied on each transition.

### StateMachine

A pooled finite state machine that manages a single active state child and handles queued transitions each physics frame.

### Velocity

Drives a `CharacterBody3D`'s translation and rotation each physics frame, with support for acceleration, deceleration, and gravity.

### Weight

Stores the entity's weight in kilograms as an inspector-editable value.

## Interfaces

### IDialogable

Contract for nodes that can participate in a dialogue session as a speaker, listener, or idle participant.

### IIdleable

Contract for nodes that can be transitioned into an idle state each physics frame.

## Scripts

### fix_armature_hierarchy.gd

An editor post-import script that removes the extra `Armature` node Blender's FBX exporter inserts, flattening the skeleton hierarchy and preventing broken `AnimationPlayer` track paths.

## Systems

### AutoFocusSpeakerSystem

Places a `CameraLure` on the main character's entity when a dialogue starts, pointing the camera toward the speaker, and removes it when the dialogue ends. Subclasses can override the lure owner, position, rotation, and creation logic.

### CamerasFollowerSystem

Pairs each active camera with an available `CameraLure` and smoothly drives the camera to the lure's transform and back.

### DayNightSystem

Drives a directional light and a procedural sky through four configurable time-of-day phases: sunrise, day, sunset, and night.

### DialogueSystem

Abstract scene-level system that creates and routes conversations between `IDialogable` nodes.

### IdleSystem

Scene-level system that drives the idle state of all idleable sibling nodes.

### TimeSystem

Advances an in-game clock every physics frame and fires an event whenever the time changes.

## Utils

### ElementsPool

A static, type-keyed object pool that reuses instances to avoid repeated heap allocations.

### NodeExtensions

Extension methods for `Godot.Node` that provide reactive sibling/child tracking and a physics raycasting helper.

## Author

**Agus Garcia**

## License

This project does not currently include a license file. All rights are reserved by the author unless otherwise specified.
