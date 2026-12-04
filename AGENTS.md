# AGENTS.md

This file describes the conventions, architecture rules, and workflows that govern
this repository. Read it in full before making any changes.

---

## Project structure

The source code is organised into five top-level categories, each with a dedicated
folder inside `ECS/`:

| Category | Folder | Purpose |
|---|---|---|
| **Components** | `ECS/Components/` | Reusable node components attached to entities. |
| **Interfaces** | `ECS/Interfaces/` | C# interfaces that define contracts across the codebase. |
| **Scripts** | `ECS/Scripts/` | Standalone scripts (e.g. GDScript editor tools). |
| **Systems** | `ECS/Systems/` | Scene-level nodes that coordinate entities and global logic. |
| **Utils** | `ECS/Utils/` | Static helpers, extension methods, and low-level utilities. |

---

## Architecture rules

### Entities (owners)

Entities are the owners of components. An entity is always one of the following
Godot node types:

- `CharacterBody3D`
- `Camera3D`

These are the only valid entity base types at this time.

### Components

- A component **may** read or write other components that belong to the **same
  owner** (i.e. sibling nodes under the same entity root).
- A component **must not** access a different entity's components, any entity
  node directly, or any system.
- Non-abstract, non-generic component classes **must** carry the `[GlobalClass]`
  attribute so Godot exposes them in the editor.
- Components **must not** be `sealed` unless that has been explicitly confirmed
  by the project owner.

### Systems

- Systems are children of the **scene root**, which is their owner.
- A system **may** access entities that live inside its scene.
- Some systems reach entities through an interface (e.g. `DialogueSystem` works
  through `IDialogable`); others query scene siblings directly (e.g.
  `CamerasFollowerSystem` tracks `Camera3D` nodes as siblings).
- Non-abstract, non-generic system classes **must** carry the `[GlobalClass]`
  attribute.
- Systems **must not** be `sealed` unless that has been explicitly confirmed by
  the project owner.

---

## Commit name convention

Every commit message must follow this format exactly:

```
<type>(<SCOPE>)[!]: <MESSAGE>
```

Where:

- **`type`** is one of: `feat`, `fix`, `chore`, `refactor`
- **`SCOPE`** is an uppercase identifier for the area being changed (e.g. the
  class name or category: `Velocity`, `DialogueSystem`, `README`, `CI`).
- **`!`** is appended (before the colon) **only** when the commit introduces a
  breaking change — written as `!` with no space, e.g. `feat(Velocity)!: …`.
- **`MESSAGE`** is a short, imperative-mood description of the change.

Examples:

```
feat(Velocity): add gravity max-speed cap
fix(StateMachine): prevent double-transition on same frame
chore(README): add ModelSwitcher entry
refactor(DialogueSystem)!: replace StartDialogue signature
```

---

## In-code documentation

Only **publicly or protectedly exposed** members (classes, methods, properties,
events, structs) are documented with XML doc comments. Internal and private
members are left undocumented.

### Inherited members

Use the compact `inheritdoc` tag — no additional text:

```csharp
/// <inheritdoc/>
public override void _EnterTree() { … }
```

### New (non-inherited) members

Use a `<summary>` block with **exactly one line**, no longer than **80
characters**:

```csharp
/// <summary>
/// Drives a CharacterBody3D's translation and rotation each physics frame.
/// </summary>
public partial class Velocity : Node { … }
```

Do **not** add `<param>`, `<returns>`, or any other tags unless the single
summary line is insufficient and cannot be made sufficient by rewording.

---

## Pre-commit checklist

Before every commit, make sure **all** of the following steps pass in order:

1. **Feature** — Create, update, delete, or patch the feature itself.
2. **README** — Create, update, delete, or patch the entry in `.github/README.md`
   to reflect the change (see _README conventions_ below).
3. **Build** — Run `dotnet build` and confirm it exits with no errors. Fix any
   errors before continuing.
4. **Tests** — Run `dotnet test` and confirm all tests pass. Fix any failures
   before continuing.
5. **Commit** — Stage all changes and commit following the _Commit name
   convention_ described above.

---

## README conventions

The README is located at **`.github/README.md`**.

It contains one section per category (`Components`, `Interfaces`, `Scripts`,
`Systems`, `Utils`). Within each section, every element in that category must
have its own `###` subsection.

Rules for maintaining the README:

- Each entry contains **only** the element's name and a **short description**
  of what it does. One to three sentences is enough.
- Do **not** list or describe exposed properties, methods, or events.
- Do **not** add cross-references to other elements unless the relationship is
  essential to understand what the element *is* (not what uses it or what it
  uses).
- Entries within each section must be sorted **alphabetically** by name.
- When adding a new element, insert it in the correct alphabetical position
  inside the appropriate section.
- When removing an element, delete its subsection entirely.
- When renaming an element, remove the old subsection and insert a new one in
  the correct alphabetical position.
