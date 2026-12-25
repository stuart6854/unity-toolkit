# Toolkit (`com.stumillman.toolkit`)

Personal toolkit for **Unity 6+**. It starts with a **Project Setup** window for new projects.

## Install

In Unity, open **Window > Package Manager**, click **+ > Install package from git URL...**, then enter:

```
https://github.com/stuart6854/unity-toolkit.git#v0.20.0
```

You can also add it to `Packages/manifest.json`:

```json
"com.stumillman.toolkit": "https://github.com/stuart6854/unity-toolkit.git#v0.20.0"
```

To get the latest commit on `main`, leave off `#v0.20.0`. Pinning a tag is recommended.

## AI coding agents

[`AGENTS.md`](AGENTS.md) in the package root is a guide for AI coding agents (Claude Code, Codex, Cursor...): namespaces, optional-package defines, conventions (pivots, axes), recipes for every runtime API and common mistakes. The **Agent Docs** step in Project Setup writes a project-level `AGENTS.md` that points to it.

## Project Setup

Open it from **Tools > Toolkit > Project Setup**. Tick the sections you want, then click **Run Selected**. You can also run each section with its own button.

| Section | What it does |
|---|---|
| Folders | Creates `Assets/_Project/{Art/{Materials,Models,Textures,Animations},Audio,Prefabs,Scenes,Scripts/{Runtime,Editor},ScriptableObjects,Settings,UI}`. Can add `.gitkeep` files. |
| Git Files | Writes a Unity `.gitignore` and `.gitattributes` to the project root (LFS rules included but commented out). Existing files are kept unless "Overwrite" is ticked. |
| Default Materials | Creates simple coloured URP Lit materials in `Assets/_Project/Art/Materials/Defaults`. Existing materials are never overwritten. |
| Utility Textures | Creates PNGs in `Assets/_Project/Art/Textures/Common`: 2x2 solids (white, black, grey, flat normal), noise (white, RGB, tileable Perlin), prototype (1m grid, checker, UV test) and gradients (horizontal, vertical, radial), each with suitable import settings. |
| Scenes | Creates `Bootstrap`, `MainMenu` and `Game` scenes in `Assets/_Project/Scenes` and adds them to Build Settings. Each can include a camera and light, organiser objects, a URP Global Volume and a ground plane with cubes. Opens `Bootstrap` and deletes the template's `SampleScene`. Existing scenes are never overwritten. |
| Project Settings | Sets company/product name and bundle ID, Linear color space, fast Enter Play Mode and Input System-only input handling (asks to restart the editor). |
| Assembly Definitions | Creates `<Product>.Runtime` and `<Product>.Editor` asmdefs in `_Project/Scripts/Runtime` and `Editor`, referencing common packages. |
| Agent Docs | Writes `AGENTS.md` in the project root for AI coding agents: product, Unity version, render pipeline, input handling, folder tree, asmdefs (namespace, references), build scenes, packages, the path to the Toolkit's own guide and Unity working rules. Only the section between the `toolkit:generated` markers is rewritten, so your notes are kept. Also creates `CLAUDE.md` with `@AGENTS.md` (or adds that line to an existing one). Rerun any time from **Tools > Toolkit > Write Agent Docs**. |
| Packages | Installs `com.unity.inputsystem`, `com.unity.cinemachine` and `com.unity.ai.navigation`. Removes unneeded template packages (Version Control, Visual Scripting, Multiplayer Center) and unused built-in modules (2D, XR/VR, analytics, video, asset bundles, terrain and more; see the list in the window). Packages already in the right state are skipped. Optional packages (Alchemy, UniTask, PrimeTween, ALINE) are installed only when ticked. PrimeTween (free UPM version) and ALINE come from the Asset Store: add them to your account, then install them from **Package Manager > My Assets**. The window reminds you and links to their store pages. |

Every list can be edited in the window. Settings are saved per project to `ProjectSettings/StuMillmanToolkit/ProjectSetupSettings.asset`.

## Editor tools

### Bootstrap Play Mode

**Tools > Toolkit > Bootstrap Play Mode** (on by default). Pressing Play starts in the first scene in Build Settings (Bootstrap), then loads the scene you were editing. Mark objects in Bootstrap with `DontDestroyOnLoad` to keep them.

If your Bootstrap code normally loads the main menu, skip that when testing another scene:

```csharp
if (!StuMillman.Toolkit.BootstrapPlayMode.WillLoadEditedScene)
    SceneManager.LoadScene("MainMenu");
```

### Prototype materials

**Tools > Toolkit > Prototype Materials** creates materials using the package's world-space triplanar shader. The grid stays 1 tile = `Tile Size` metres however objects are scaled or rotated. Pick a preset colour (Floor, Wall, Interactive, Water, Vegetation, Danger, Special), a pattern (Grid, Checker, Plain) and click **Create Material**. **Create Default Set** makes one grid material per preset. Lighting is simple: main light with shadows, ambient and fog (no additional lights).

### Greybox shapes

Parametric shapes for blocking out levels. Each one is a `GreyboxShape` component that rebuilds its mesh when you change its fields. The mesh isn't saved into the scene, so scene files only store the settings.

- **Create:** **GameObject > Toolkit > Greybox**, or the **Greybox** Scene view overlay (**Tools > Toolkit > Greybox Palette**). Shapes spawn where the Scene view is looking, snapped to the grid.
- **Edit:** drag the face handles in the Scene view to resize. The opposite face stays put and sizes snap (default 0.25 m). The Inspector only shows the fields the shape uses, plus colour swatches for the prototype materials.
- **Defaults:** prototype materials (Floor for floors, Wall for everything else), plus a BoxCollider for Box/Floor and a MeshCollider for other shapes.
- **Finish:** **Bake to Mesh Asset** saves the mesh to `Assets/_Project/Art/Models/Greybox` and removes the component.
- Snap and handle settings are in the overlay and in **Preferences > Toolkit**.

| Group | Shapes | Extra fields |
|---|---|---|
| Basics | Box, Ramp, Cylinder, Cone, Sphere, Capsule, Torus | `segments`; Torus `thickness` |
| Traversal | Stairs, SpiralStairs, CurvedRamp, Arch, DoorFrame, Pillar | `steps`, `innerRadius`, `angle`, `thickness` |
| Architecture | Wall, Floor, Room, CornerWall, TWall | `openings` (doors/windows), `thickness`, `capped` (Room ceiling) |
| Reference | ReferenceFigure (1.8 m), JumpGauge, Grid Floor | `steps` |

Sizes are in metres. Most shapes have their pivot at the bottom centre and face +Z. The exceptions: Floor (pivot on the top surface), Room (pivot on the floor), CornerWall (pivot at the outer corner), and SpiralStairs/CurvedRamp (pivot at the centre of the curve). Each `GreyboxShapeType` value documents what `size` means for that shape.

**Scripting and AI agents.** In editor code, use `GreyboxEditorUtility.Create`, which records Undo, places the shape in the open scene or prefab, and sets up materials. At runtime, use `GreyboxShape.Create`. Change fields, then call `Rebuild()`.

```csharp
using StuMillman.Toolkit.Greybox;
using StuMillman.Toolkit.Editor.Greybox;

var room = GreyboxEditorUtility.Create(GreyboxShapeType.Room, Vector3.zero, new Vector3(8, 3, 6));
room.openings.Add(GreyboxOpening.Window(2.5f));
room.capped = true;
room.Rebuild();

GreyboxEditorUtility.Create(GreyboxShapeType.Stairs, new Vector3(0, 0, 6), new Vector3(2, 3, 4));
var wall = GreyboxEditorUtility.Create(GreyboxShapeType.Wall, new Vector3(4, 0, 0), new Vector3(6, 3, 0.2f), yaw: 90);
wall.openings.Add(GreyboxOpening.Door(-1.5f));
wall.Rebuild();
```

### VFX Library and particle preview

**Tools > Toolkit > VFX Library** creates starter particle prefabs in `Assets/_Project/Prefabs/VFX`:

| Category | Effects |
|---|---|
| Combat | HitSparks, MuzzleFlash, Explosion |
| Weapons | MuzzleFlashLarge (with light pop), ShellEject, BulletTracer, BarrelSmoke |
| Impacts | Impact_Concrete, Impact_Metal, Impact_Wood, Impact_Dirt, Impact_Water, Impact_Glass |
| Blood | BloodHit, BloodSpray (use the **Blood Colour** setting) |
| Environment | DustPuff, FootstepDust, SmokeColumn, Fire |
| Pickups & Magic | PickupSparkle, MagicTrail, HealBurst, LevelUpRing |

Tick the ones you want, optionally pick a tint (e.g. blue sparks), and click **Create**. They use the toolkit's particle textures and URP particle materials, which are created if missing. Hit and muzzle effects point along +Z, so align them to the hit normal. The smoke material uses soft particles, which need **Depth Texture** turned on in your URP asset.

When you select a particle effect, the **Particle Preview** overlay appears in the Scene view. It can loop one-shot effects, restart, play/pause, change the simulation speed and show live stats.

### Impact kit and combat effects

**Create Impact Kit** (in the VFX Library window, or **Tools > Toolkit > Create Impact Kit**) sets up everything the `Impacts` API needs:

- The weapon, impact and blood effects above.
- Decal prefabs (`Decal_BulletHole`, `Decal_BloodSplat`, `Decal_Scorch`) using URP Decal Projectors. The blood colour is baked into the splat texture.
- The **Decal** renderer feature on your URP renderers (added if missing).
- `Assets/_Project/Resources/ImpactLibrary.asset`, which maps each surface to its effect, decal and sounds. `Impacts` loads it automatically. Add your own impact sounds there.

To apply a new blood colour or tint, tick **Overwrite Existing** and run it again.

```csharp
using StuMillman.Toolkit.Effects;

void Fire()
{
    Impacts.MuzzleFlash(muzzle);              // flash + light + barrel smoke, attached to the muzzle (+Z forward)
    Impacts.EjectShell(ejectionPort);         // casing thrown to the port's +X
    if (Physics.Raycast(muzzle.position, muzzle.forward, out var hit, 200f))
    {
        Impacts.Tracer(muzzle.position, hit.point);
        Impacts.Hit(hit);                     // surface effect, bullet hole, sound (blood for Flesh)
    }
}

Impacts.Blood(hitPoint, bulletDirection, heavy: true);  // spray + splat on the wall behind or the floor
Impacts.Explosion(position);                             // explosion + scorch mark below
```

- **Surfaces:** add a **Surface** component (Concrete, Metal, Wood, Dirt, Water, Glass, Flesh) to a collider or a parent. Alternatively, name its Physics Material with the type (e.g. `PM_Metal`). Anything else uses the library's fallback (Concrete).
- **Pooling:** everything is pooled through `VfxPool.Spawn(prefab, position, rotation)`. Effects return to the pool when their particles finish. Decals fade after `decalLifetime`, and the oldest are removed beyond `maxDecals`.
- **Hit Flash** component: `GetComponent<HitFlash>().Flash()` briefly tints a character's renderers. It uses property blocks, so materials aren't changed.
- **Damage Vignette** component (URP): `DamageVignette.Instance.Hit()` and `.SetHealth(hp / maxHp)` give a red edge flash and a pulsing low-health vignette. The camera needs **Post Processing** enabled.

### Hierarchy headers

Objects named like `--- Managers ---` show as coloured bars in the Hierarchy. Each name always gets the same colour. Toggle with **Tools > Toolkit > Hierarchy Headers**. In builds, their children move up a level and the headers are removed, so they cost nothing at runtime.

### Scene switcher

On Unity 6.3+, a dropdown in the main toolbar lists the Build Settings scenes. If it's hidden, right-click the toolbar to show **Toolkit/Scene Switcher**. On earlier versions, use **Tools > Toolkit > Switch Scene...**.

### Auto-save and Play Mode tint

Configure both in **Edit > Preferences > Toolkit** (per user):

- **Auto-save** saves dirty scenes and assets every N minutes, before entering Play Mode and when Unity loses focus. Untitled scenes are skipped.
- **Play Mode tint** sets Unity's built-in Playmode tint colour, so it's obvious when you're playing.

### Screenshots

**Tools > Toolkit > Screenshot**. Press **F12** to capture the Game view, or use the x2/x4 menu items. Files are saved to `<Project>/Screenshots` (git-ignored).

## Blender sync

Exports from Blender (4.2+) to your Unity project on save, with an optional live preview in the Scene view.

1. In Unity, open **Tools > Toolkit > Blender Sync**, check the folders, click **Apply**, then **Install Add-on**.
2. Restart Blender and tick **Toolkit Unity Sync** in **Edit > Preferences > Add-ons**.
3. Save your `.blend` files in `<project>/Blender/`. Keep them out of `Assets`, or Unity imports them a second time.
4. Save in Blender. `Blender/Props/Crate.blend` becomes `Assets/_Project/Art/Models/Blender/Props/Crate.fbx`.

The options are in Blender's 3D View sidebar (**N** > **Unity**): export on save, one FBX per file or per top-level collection, file name, and the live link. In per-collection mode, objects outside a collection aren't exported.

| In Blender | In Unity |
|---|---|
| Object facing -Y (Front view) | Faces +Z, with zero rotation and a scale of 1. Rigged files get a -90 X rotation on the root |
| `UBX_`, `USP_`, `UCP_`, `UCX_`, `UMC_` name prefix | Box, sphere, capsule, convex mesh or concave mesh collider, without a renderer |
| `_LOD0`, `_LOD1`... name suffix | `LODGroup`, with screen heights from the settings |
| Material `Wood` | Project material `Wood` or `M_Wood` if there is one, else the fallback or the imported material |
| Object or collection name starting with `_`, or object disabled in renders | Not exported (collision shapes always are) |

The rules only apply to FBX files in the models folder.

**Live link:** turn it on in the Unity settings page and in Blender's sidebar. Edits appear in the active scene as you make them. If the model is already in the scene, the preview takes its place there and the model is hidden in the Scene view (not the Game view). The preview is never saved. Saving in Blender replaces it with the real import. It pauses in Play Mode, and only accepts connections from your own computer.

## Build info

Every build is stamped with the version, a build number, the git commit and branch, and the build time:

```csharp
using StuMillman.Toolkit;

var info = BuildInfo.Current;
versionLabel.text = info.ShortString;   // "v0.3.0 (42)"
Debug.Log(info.ToString());             // "v0.3.0 (42) a1b2c3d [main] 2026-10-29 14:03 UTC"
// Also: info.Version, info.BuildNumber, info.Commit, info.Branch, info.IsDirty, info.BuildTimeUtc
```

- The build number goes up by 1 on each build. It's saved in `ProjectSettings/StuMillmanToolkit/BuildNumber.txt` (commit this file), and is also used for the Android version code and iOS/macOS build number.
- In the editor, `Current` returns live values (the last build number, current git state).
- Needs `git` on the PATH for commit/branch. Without it they show as `unknown`.

## Runtime

### `[ResetOnPlay]`

With fast Enter Play Mode (no domain reload), static fields keep their values between plays. Mark them to restore their initial value each time you press Play:

```csharp
using StuMillman.Toolkit;

public static class Score
{
    [ResetOnPlay] public static int Current;
    [ResetOnPlay] static readonly List<string> Log = new();   // readonly collections are cleared and refilled
}
```

### Scene loader (needs UniTask)

```csharp
using StuMillman.Toolkit.Scenes;

await SceneLoader.Load("Game");                          // fade out, load, fade in
await SceneLoader.Load("Game", loadingScene: "Loading"); // via a loading scene
SceneLoader.FadeDuration = 0.5f;                          // also FadeColor, DefaultLoadingScene, MinLoadingSceneTime
// In your loading scene UI: progressBar.value = SceneLoader.Progress;
```

Scenes must be in Build Settings. The fade overlay needs UGUI (`com.unity.ugui`); without it, scenes still load with no fade.

### UI helpers (needs PrimeTween)

```csharp
using StuMillman.Toolkit.UI;

panel.FadeIn();                                   // CanvasGroup
menuRect.SlideIn(new Vector2(0, -200));           // RectTransform, from below
popup.transform.PopIn();
errorText.rectTransform.Shake();

root.Q("settings").FadeIn();                      // UI Toolkit VisualElement
root.Q("toast").SlideIn(new Vector2(0, 100));
```

All helpers return a PrimeTween `Tween` (so you can `await` or chain them) and use unscaled time by default, so they work while the game is paused.

### Input prompts (needs the Input System)

Show the bound control for the current device, e.g. "Press (A) to jump" on Xbox or "Press [Space] to jump" on keyboard. Prompts switch when the player changes device and update when bindings change.

**Set up icons (once per project):**

1. **Tools > Toolkit > Input Prompts > Download Kenney Input Prompts (CC0)**, unzip it and copy the folder into `Assets`.
2. **Tools > Toolkit > Input Prompts > Import Icons From Folder...** and pick that folder. This fills `Assets/_Project/Settings/InputPrompts/Resources/InputPromptIcons.asset` and builds a TMP sprite asset.
3. To use your own icons, edit the entries in that asset and click **Rebuild Sprite Asset**.

**TextMeshPro:** add **Input Prompt Text** to a TMP text and set its template, e.g. `Press {Jump} to jump` or `{Player/Interact} Open`.

**UI Toolkit:**

```xml
<StuMillman.Toolkit.Input.InputPromptElement template="Press {Jump} to jump" icon-size="28" />
```

**Code:**

```csharp
using StuMillman.Toolkit.Input;

var text = InputPrompts.FormatPlain("Press {Jump}", InputDeviceTracker.Current); // "Press [Space]"
InputDeviceTracker.Changed += family => Debug.Log(family);
```

Actions default to the project-wide actions (**Project Settings > Input System Package**). Set `InputPrompts.Actions` or the component's field to use another asset. Controls without an icon use `[Display Name]` text.

### Sound cues

**Create > Toolkit > Sound Cue**: random clip (no repeats), volume/pitch ranges, 2D/3D, distances, mixer group, cooldown. **Play** in the Inspector previews it. Sounds go through a pool of AudioSources (`SoundPlayer`, max 32 voices; the oldest is reused).

```csharp
[SerializeField] SoundCue footstep;
footstep.Play(transform.position);   // 3D at a point
uiClick.Play();                      // 2D
engine.PlayAttached(transform);      // follows the object
```

### Toasts, damage numbers and stats (UI Toolkit, no setup)

These create their own screen overlay on first use. You don't need a Canvas, UIDocument or assets.

```csharp
Toasts.Show("Checkpoint reached", ToastType.Success);           // StuMillman.Toolkit.UI
DamageNumbers.Show(hit.point, 42f, critical: true);
DamageNumbers.Show(pos, "+25", Color.green);
StatsOverlay.Enable();                                          // StuMillman.Toolkit.Diagnostics, F3 toggles
```

- Toasts stack in a corner (`Toasts.Position`, `Duration`, `MaxVisible`).
- Damage numbers rise, drift and fade, pop in on criticals, and are pooled.
- The **Stats Overlay** (component, or `StatsOverlay.Enable()`) shows:
  - FPS with min/max and a frame-time graph with 60/30 FPS lines
  - memory, GC heap and GC allocations per frame
  - draw calls, batches, SetPass calls and triangles

  Draw calls, batches, SetPass and GC per frame need the Editor or a Development Build. By default the overlay only runs in those (`developmentOnly`).

### ScriptableObject variables, events and runtime sets

`StuMillman.Toolkit.Data`. Create them under **Create > Toolkit**.

| Type | Use |
|---|---|
| `FloatVariable`, `IntVariable`, `BoolVariable`, `StringVariable`, `Vector3Variable` | Shared values with a `Changed` event. They reset to `initialValue` when Play Mode starts. The Inspector shows the live value. |
| `FloatReference`, `IntReference`, ... | Fields that are either a constant or a variable, chosen in the Inspector with a dropdown. |
| `GameEvent`, `IntEvent`, `FloatEvent`, `StringEvent`, `GameObjectEvent`, `Vector3Event` | Events in assets. Raise them from code; listen in code or with `GameEventListener` / `IntEventListener` (UnityEvents). The Inspector has a **Raise** button in Play Mode. |
| `GameObjectSet` + `RuntimeSetMember` | Live lists of objects (e.g. all enemies). `Closest(position)` is included. |

```csharp
public FloatReference moveSpeed = new(5f);
[SerializeField] FloatVariable health;
[SerializeField] GameEvent playerDied;

health.Value -= damage;
if (health.Value <= 0f) playerDied.Raise();
```

### Interaction

`StuMillman.Toolkit.Interaction`.

- **Interactor** (on the player) targets what the camera looks at within `reach`. If there's nothing, it falls back to the nearest interactable in front within `proximityRadius`. It shows a prompt (e.g. "[E] Open", with input prompt icons if set up) and handles press and hold, with a progress ring.
  - Input: assign an Interact action, or it uses E / the gamepad west button.
  - It also holds a simple inventory (`AddItem`, `HasItem`, `RemoveItem`).
- **Interactable** is the base class. Settings: `prompt`, `holdDuration`, a sound cue, a toast, a `GameEvent` to raise and an `onInteract` UnityEvent. Needs a collider for look-at targeting.
- Built-ins:
  - **Door**: rotates on a hinge (swinging away from the player) or slides. Can be locked, optionally unlocked by an item.
  - **Pickup**: adds an item. Can be collected on touch.
  - **Button**: press animation and cooldown.
  - **Lever**: on/off, with events and an optional `BoolVariable`.

```csharp
public class Terminal : Interactable
{
    protected override bool OnInteract(Interactor who)
    {
        Toasts.Show("Access granted");
        return true; // false = nothing happened (no sound/toast/events)
    }
}
```

## Releasing

1. Bump `version` in `package.json`.
2. Add a `## [x.y.z]` section to `CHANGELOG.md`.
3. Push to `main`. The **Release** workflow creates the `vx.y.z` tag and a GitHub release.

## License

MIT. See [LICENSE.md](LICENSE.md).
