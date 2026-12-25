# Toolkit: guide for AI coding agents

This is the guide for `com.stumillman.toolkit`, written for AI coding agents (Claude Code, Codex, Cursor and others) working in a Unity 6+ project that uses this package. The README is for people; this file is for writing code against the package.

## Ground rules

- **Assemblies.** Runtime code is in `StuMillman.Toolkit` (auto-referenced). Editor code is in `StuMillman.Toolkit.Editor`. If your project uses asmdefs, add `StuMillman.Toolkit` to their `references`.
- **Namespaces.** Each one matches its folder: `StuMillman.Toolkit`, `.Audio`, `.Data`, `.Diagnostics`, `.Effects`, `.Greybox`, `.Input`, `.Interaction`, `.Scenes`, `.UI`. Editor code is under `StuMillman.Toolkit.Editor.*`.
- **`Input` name clash.** Inside any namespace that starts with `StuMillman.Toolkit`, `Input` resolves to the namespace `StuMillman.Toolkit.Input`, not to the class. Write `UnityEngine.Input.GetKey(...)` there. The same applies to `Audio`, `Data`, `UI` and `Effects` if you ever need a type with one of those names from another namespace.
- **Optional dependencies.** Features compile only when their package is installed:

  | Define | Package | Unlocks |
  |---|---|---|
  | `TOOLKIT_UNITASK` | `com.cysharp.unitask` | `SceneLoader`, `ScreenFader` |
  | `TOOLKIT_PRIMETWEEN` | `com.kyrylokuzyk.primetween` | `UGUITweenExtensions`, `UIToolkitTweenExtensions` |
  | `TOOLKIT_UGUI` | `com.unity.ugui` | `ScreenFader`, `InputPromptText`, TMP sprite icons |
  | `TOOLKIT_UITOOLKIT` | `com.unity.modules.uielements` | `RuntimeOverlay`, `Toasts`, `DamageNumbers`, `StatsOverlay`, interaction prompts |
  | `TOOLKIT_INPUTSYSTEM` | `com.unity.inputsystem` ≥ 1.8 | `InputPrompts`, `InputDeviceTracker`, Input System bindings |
  | `TOOLKIT_URP` | `com.unity.render-pipelines.universal` | decals in `Impacts`/`VfxPool`, `DamageVignette` |

  Check `Packages/manifest.json` before you use a gated API. If the package is missing, the type doesn't exist and you get a compile error, not a runtime one.
- **Fast Enter Play Mode.** Project Setup turns off domain reload, so static state survives between plays. Reset statics with `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`, or mark static fields `[ResetOnPlay]` (editor only; it restores the initial value).
- **One `MonoBehaviour` or `ScriptableObject` per file**, named the same as the class, or Unity can't serialize it.
- **Units and axes.** 1 unit = 1 metre. Y is up. Effects and muzzles point along local **+Z**. Shell ejection goes toward **+X**.
- **Logs** start with `[Toolkit]`.

## Recipes

### Greybox (`StuMillman.Toolkit.Greybox`)

```csharp
// Parametric shape. The mesh regenerates from the fields, and the collider is generated too.
var stairs = GreyboxShape.Create(GreyboxShapeType.Stairs, new Vector3(0, 0, 5), new Vector3(2, 3, 4), yaw: 90f);
stairs.steps = 12; stairs.Rebuild();

var wall = GreyboxShape.Create(GreyboxShapeType.Wall, Vector3.zero, new Vector3(6, 3, 0.2f));
wall.openings.Add(GreyboxOpening.Door(position: -1.5f));   // position = offset along the wall's X
wall.openings.Add(GreyboxOpening.Window(position: 1.5f));
wall.Rebuild();
```

- **Shapes:**
  - **Basics:** `Box`, `Ramp`, `Cylinder`, `Cone`, `Sphere`, `Capsule`, `Torus`
  - **Traversal:** `Stairs`, `SpiralStairs`, `CurvedRamp`, `Arch`, `DoorFrame`, `Pillar`
  - **Architecture:** `Wall`, `Floor`, `Room`, `CornerWall`, `TWall`
  - **Reference:** `ReferenceFigure` (1.8 m person), `JumpGauge`
- **Fields:** `size`, `segments`, `steps`, `thickness`, `innerRadius`, `angle`, `capped`, `openings`, `generateCollider`. Call `Rebuild()` after you change them from code.
- **Pivots** (from `GreyboxShape.PivotFraction(type)`):
  - Most shapes: bottom centre `(0.5, 0, 0.5)`
  - `Floor`: top centre `(0.5, 1, 0.5)`, so the walkable surface sits at the transform
  - `CornerWall`: corner `(0, 0, 0)`
  - `TWall`: `(0.5, 0, 0)`
- **Meshes and baking.** Meshes aren't saved into scenes; they're rebuilt on load. To make a real asset, use the **Bake** button or `GreyboxEditorUtility` (editor), which writes to `Assets/<root>/Art/Models/Greybox`.
- **Editor menus.** `GameObject > Toolkit > Greybox > *` creates shapes, and the palette is at `Tools > Toolkit > Greybox Palette`.

### Combat effects (`StuMillman.Toolkit.Effects`)

Run `Tools > Toolkit > Create Impact Kit` once. It creates the prefabs and `Resources/ImpactLibrary.asset`, and adds the URP decal feature.

```csharp
if (Physics.Raycast(ray, out var hit, 100f))
{
    Impacts.Hit(hit);                                   // surface-aware sparks, dust, decal and sound
    Impacts.Tracer(muzzle.position, hit.point);
}
Impacts.MuzzleFlash(muzzle);                            // muzzle +Z forward
Impacts.EjectShell(ejectionPort);                       // throws toward +X
Impacts.Blood(hit.point, ray.direction, splat: true);
Impacts.Explosion(point, scorch: true);
GetComponent<HitFlash>().Flash();                       // keeps existing MaterialPropertyBlocks
DamageVignette.Instance?.Hit(0.6f);                     // URP only
```

- **Surfaces.** Add a `Surface` component (`type = SurfaceType.Metal`, etc.) to colliders, or the library fallback is used. The types are `Default`, `Concrete`, `Metal`, `Wood`, `Dirt`, `Water`, `Glass` and `Flesh`.
- **Spawning.** Spawn any prefab pooled with `VfxPool.Spawn(prefab, pos, rot, parent, lifetime, fadeTime)`. With `lifetime` 0 it returns to the pool once its particles finish. Never `Destroy` pooled instances; call `VfxPool.Release(go)`.

### Audio (`StuMillman.Toolkit.Audio`)

```csharp
public SoundCue footstep;               // ScriptableObject: clips, volume/pitch ranges, avoidRepeat, output mixer
footstep.Play(transform.position);      // 3D at a point
footstep.PlayAttached(transform);       // follows a transform
uiClick.Play();                         // 2D
SoundPlayer.PlayClip(clip, pos, volume: 0.8f, spatialBlend: 1f);   // one-off clip, pooled source
```

`SoundPlayer` pools `AudioSource`s, with `SoundPlayer.MaxVoices` as the limit. Sources are reset to defaults every time they're acquired.

### Data: ScriptableObject variables, events and sets (`StuMillman.Toolkit.Data`)

- **Variables:** `FloatVariable`, `IntVariable`, `BoolVariable`, `StringVariable`, `Vector3Variable`.
  - Read and write with `.Value`, and listen with the `Changed` event.
  - In the editor, values reset to `initialValue` when you enter Play Mode.
- **References:** `FloatReference`, `IntReference`, `BoolReference`, `StringReference`, `Vector3Reference`.
  - Serialized fields that hold either a constant or a variable. Both convert implicitly to the value.
- **Events:** `GameEvent` (`Raise()`), `IntEvent`, `FloatEvent`, `StringEvent`, `GameObjectEvent`, `Vector3Event` (`Raise(value)`).
  - Subscribe with `Raised += ...`, or add a `*EventListener` component with a `UnityEvent` response.
- **Runtime sets:** `RuntimeSet<T>` / `GameObjectSet`.
  - `RuntimeSetMember` adds its GameObject to the set while it's enabled.
  - `GameObjectSet.Closest(pos)` returns the nearest member.

```csharp
[SerializeField] FloatReference maxHealth = new(100f);
[SerializeField] FloatVariable health;
[SerializeField] GameEvent onDied;

void Damage(float amount)
{
    health.Value -= amount;
    if (health.Value <= 0f) onDied.Raise();
}
```

### Interaction (`StuMillman.Toolkit.Interaction`)

- **Player.** Put an `Interactor` on the player. It does look-at raycasts and proximity checks, and handles press and hold input (`interactAction` or `interactKey`). It also has a small inventory: `AddItem`, `HasItem`, `RemoveItem`, `Count`.
- **Interactables** need a collider. The built-in ones are `Door` (rotate or slide, locked, `requiredItem`), `Pickup` (`itemId`, `amount`, `autoPickup`), `InteractButton` and `Lever` (can drive a `BoolVariable`).
- **Hold to interact:** set `holdDuration` > 0.
- **Custom interactables** subclass `Interactable`. Return `false` from `OnInteract` when nothing happened, and the sound, toast and events are skipped.

```csharp
public class Terminal : Interactable
{
    public override string PromptText => "Hack";
    protected override bool OnInteract(Interactor who)
    {
        if (!who.HasItem("Keycard")) { ShowToast("Need a keycard", 2); return false; }
        return true;
    }
}
```

### Runtime UI (`StuMillman.Toolkit.UI`, UI Toolkit)

No setup is needed. The overlay creates its own `UIDocument` and `PanelSettings`.

```csharp
Toasts.Show("Checkpoint reached", ToastType.Success);
DamageNumbers.Show(hit.point, 42, critical: true);
var hud = RuntimeOverlay.Layer("HUD", order: 0);          // VisualElement layer to add your own UI to
if (RuntimeOverlay.WorldToOverlay(worldPos, cam, out var p)) marker.style.translate = new Translate(p.x, p.y);
StatsOverlay.Enable();                                     // FPS, graph, memory, draw calls, GC. F3 toggles.
```

Tweens need PrimeTween. Both `VisualElement` and uGUI targets get the same set: `FadeIn`/`FadeOut`, `SlideIn`/`SlideOut`, `PopIn`/`PopOut` and `Shake`.

### Input prompts (`StuMillman.Toolkit.Input`, Input System)

- **Templates.** `InputPrompts.FormatPlain("Press {Jump} to jump", InputDeviceTracker.Current)` fills in the binding for the current device. Tokens are action names (`{Jump}`) or `{Map/Action}`.
- **Devices.** `InputDeviceTracker.Current` and its `Changed` event track the device family: `KeyboardMouse`, `Xbox`, `PlayStation`, `Switch` or `Gamepad`.
- **UI components.** Use `InputPromptText` (TMP) or `InputPromptElement` (UI Toolkit, UXML tag) to display prompts. Set `InputPrompts.Actions` and `InputPrompts.Icons` once at startup.

### Scenes (`StuMillman.Toolkit.Scenes`, UniTask)

```csharp
await SceneLoader.Load("Game");                       // fade out, load, fade in
await SceneLoader.Load("Game", loadingScene: "Loading");
```

### Bootstrap and build info (`StuMillman.Toolkit`)

- **Bootstrap Play Mode** (editor toggle) always enters Play Mode through the Bootstrap scene and then loads the scenes you were editing.
  - Bootstrap code should check `BootstrapPlayMode.WillLoadEditedScene` and skip loading the main menu when it's true.
  - It's false in builds, and it clears once the edited scene loads.
- **Build info.** `BuildInfo.Current` exposes `Version`, `BuildNumber`, `Commit`, `Branch`, `IsDirty`, `BuildTimeUtc` and `ShortString`. It's filled in at build time.

### Blender sync (`StuMillman.Toolkit.Editor.Blender`, editor only)

- `.blend` files go in `<project>/Blender/`, not in `Assets`. Saving one writes an FBX to the models folder (default `Assets/<root>/Art/Models/Blender`), mirroring subfolders. Don't edit those FBX files; the next save overwrites them.
- Both folders are set in `ProjectSettings/StuMillmanToolkit/BlenderSync.json`.
- **Axes:** Blender `(x, y, z)` becomes Unity `(-x, z, -y)`. Model with the front facing Blender's -Y so it faces +Z in Unity.
- **Names:** `UBX_` box, `USP_` sphere, `UCP_` capsule, `UCX_` convex and `UMC_` concave colliders; `_LOD0`, `_LOD1`... for LODs; a leading `_` isn't exported.
- **Materials** match project materials by name (`Wood` finds `Wood` or `M_Wood`).
- Objects named `[Blender] ...` in a scene are the live link's temporary preview. Don't reference or save them.

## Editor tools (menus)

| Tool | Where |
|---|---|
| Project Setup | `Tools > Toolkit > Project Setup` |
| Prototype Materials | `Tools > Toolkit > Prototype Materials` |
| VFX Library (generates particle prefabs) | `Tools > Toolkit > VFX Library` |
| Impact Kit | `Tools > Toolkit > Create Impact Kit` |
| Greybox Palette | `Tools > Toolkit > Greybox Palette` |
| Scene Switcher | `Tools > Toolkit > Switch Scene...` |
| Agent docs (this project's AGENTS.md) | `Tools > Toolkit > Write Agent Docs` |
| Blender Sync | `Tools > Toolkit > Blender Sync` |
| Preferences | `Preferences > Toolkit` |

Hierarchy headers: name a GameObject `--- Name ---` to make it a header. Headers are stripped from builds.

## Common mistakes

- Calling a gated API (`Toasts`, `SceneLoader`, `Impacts` decals) without its package installed. Check the table above.
- Writing `Input.GetAxis` inside a `StuMillman.Toolkit.*` namespace, or in project code with a `using` that brings the `Input` namespace into scope.
- Using `Destroy` on objects from `VfxPool`.
- Editing a `GreyboxShape`'s `MeshFilter.sharedMesh` directly. It's regenerated; change the fields and call `Rebuild()` instead.
- Static caches that leak between plays because domain reload is off.
- Expecting `GreyboxShape` meshes to exist in a build without baking. They're generated at runtime in `OnEnable`, which works, but baking is cheaper.
