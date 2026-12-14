# Kosucu Adam (Runner Man)

**▶ Live version (WebGL): https://onur-kaan.github.io/KosucuOyunu/**
· Demo video: _TODO: add the YouTube (unlisted) / Google Drive link_
· Release: https://github.com/Onur-Kaan/KosucuOyunu/releases/tag/v1.0

| | |
|---|---|
| Course | Computer Graphics, Winter Semester 2026/27, International Balkan University |
| Lecturer | Asst. Amra Abazi |
| Team | Onur Kaan Şen (student ID: _TODO_) |
| Engine | Unity **6000.2.15f1** (Unity 6), Universal Render Pipeline 17.2 |

## Description

Kosucu Adam ("runner man" in Turkish) is a short 3D arcade runner. A small robot runner sprints along a
winding road that floats between two rivers of lava, from a start line to a finish gate about 1.4 km away.
The player switches between three lanes, jumps over barriers and collects coins. Wooden crates block lanes;
the player can dodge them or shoot them with a mouse click, which knocks them away with physics.
The run takes about 1.5 minutes; with the menu, retries and the debug views a session lasts 3–10 minutes.
The goal of the project is to show the whole graphics pipeline in one small game: transformations,
procedural modeling with Bézier curves, texture mapping, hand-written HLSL shaders, URP rendering with baked
lighting and post-processing, and animation and physics.
Almost every asset is generated from code (track mesh, textures, sky, character, sounds), so the whole game
can be rebuilt with one menu command.

## Screenshots

All images are in [`docs/images`](docs/images). The gameplay renders are made reproducibly by
`Kosucu > 7 Capture Screenshots` (`ScreenshotCapture.cs`); `Tools/make_gif.py` turns its frames into the GIF.

![Gameplay GIF](docs/images/gameplay.gif)

| | |
|---|---|
| ![Main menu](docs/images/menu.png) | ![Running between the lava rivers](docs/images/run.png) |
| Main menu (spot + rim light, Blinn-Phong runner) | Gameplay: Bézier track, coins, lamps, lava |
| ![Tunnel](docs/images/tunnel.png) | ![Top-down orthographic camera](docs/images/topdown.png) |
| Tunnel lit by realtime spot lights with shadows | Orthographic top-down camera (C key) |
| ![Blender crate in game](docs/images/crate_shot.png) | ![Flat shading](docs/images/shading_flat.png) |
| The Blender crate in the game | Same view with flat shading (F7) |
| ![Windmill](docs/images/windmill.png) | ![Finish gate](docs/images/finish.png) |
| Windmill hierarchy (tower → rotor → lantern) | Finish gate with the Fresnel hologram |

> Note: `docs/` holds both the GitHub Pages site (the WebGL build) and the documentation material
> (images, `Presentation.pptx`). On Windows `Docs` and `docs` are the same folder, so one lowercase folder is used.

## Controls

| Input | Action |
|---|---|
| A / D, Left / Right arrows (gamepad: D-pad) | Change lane |
| Space / W / Up arrow (gamepad: A) | Jump |
| Left mouse button (gamepad: right trigger) | Shoot: ray cast from the camera through the cursor |
| C (gamepad: Y) | Switch perspective follow camera ↔ orthographic top-down camera |
| Esc / P (gamepad: Start) | Pause menu: resume, restart, main menu |
| Space during the intro | Skip the camera fly-in |
| F3 | Debug panel: FPS, lantern local/world position |
| F5 / F6 / F7 | Toggle shadows / toggle post-processing / cycle per-pixel, Gouraud and flat shading |

## How to run

1. Install Unity **6000.2.15f1** with WebGL Build Support and Windows Build Support.
2. Clone the repository with Git LFS (`git lfs install` first), open the folder in Unity Hub.
3. Open `Assets/KosucuOyunu/Scenes/MainMenu.unity` and press Play.
4. Render pipeline: URP (`Assets/KosucuOyunu/Settings/URP_Pipeline.asset`), Linear colour space.
5. To regenerate everything (textures, sounds, character, scenes, lightmaps, occlusion data):
   menu **Kosucu → Build Everything**. Builds: **Kosucu → Build WebGL (docs)** and **Kosucu → Build Windows**.
   Command line:
   `Unity.exe -batchmode -quit -projectPath . -executeMethod KosucuOyunu.EditorTools.BuildTools.BuildEverything`

## Model → View → Projection in this scene

Every vertex of the runner starts in **object space** (the skinned mesh is first deformed by its bones).
The **model matrix** of the runner is rebuilt every frame by `RunnerController`: its position is the point on
the Bézier track plus the lane offset and jump height, and its rotation is `LookRotation(trackForward, up)` with a
roll for the lean. Model × vertex gives the **world position**. The **view matrix** is the inverse of the camera's
transform; `FollowCamera` builds that transform from vectors (camera position behind the runner, forward = towards
the look-ahead point, right = up × forward, up = forward × right). View × world gives **camera space**.
Finally the **projection matrix** maps camera space to clip space: perspective with a field of view that widens
from 60° to 78° as the runner speeds up, or orthographic (size 16) in the top-down view (C key).
In our HLSL shaders this is `GetVertexPositionInputs` / `TransformWorldToHClip`, i.e. `P · V · M · v`;
the GPU then divides by w and maps to the viewport.

## Why quaternions (no gimbal lock)

Euler angles store a rotation as three successive rotations about fixed axes. When the middle rotation reaches
±90°, the first and third axes line up and one degree of freedom is lost (gimbal lock); interpolating Euler angles
also takes uneven, curved paths. A unit quaternion stores the rotation as one axis and angle, so it has no
special angles. `Quaternion.Slerp` moves along the shortest arc on the 4D unit sphere with constant angular speed.
We use `Quaternion.LookRotation` + `Quaternion.Slerp` for the runner's heading and lean (`RunnerController`),
for the follow camera (`FollowCamera`), and quaternion keyframes (`m_LocalRotation.xyzw` +
`EnsureQuaternionContinuity`) for every bone and door animation.

## Texture filtering and mip maps

All tiling textures (road, ground, crate, fabric, lava noise) use **mip maps + trilinear filtering + 8×
anisotropic filtering**. The road is seen at very grazing angles over long distances; without mip maps the
stone pattern shimmers (aliasing), and without anisotropy the far road becomes blurry. Wrap mode is Repeat
because the textures are tileable and the UVs run far beyond 0–1. Masks and normal maps are imported as linear
(not sRGB) data. The panoramic sky has **no mip maps** and bilinear filtering: mip selection jumps at the seam
where u wraps from 1 to 0 and would draw a visible line.

## Topic mapping

Scene names: `MainMenu` and `Game` (in `Assets/KosucuOyunu/Scenes`). Scripts in `Assets/KosucuOyunu/Scripts`,
editor tools in `Assets/KosucuOyunu/Editor`, shaders in `Assets/KosucuOyunu/Shaders`.

### 3.1 Transformations

| Requirement | Where | Explanation |
|---|---|---|
| [M] Transform hierarchy, local vs world | Game / `Windmills/Windmill` → `Rotor` → `Lantern`; `Windmill.cs`; F3 panel (`DebugMenu.cs`) | The rotor only rotates in its local space; the lantern (grandchild) keeps a constant local position but its world position moves on a circle. The F3 panel shows both values live. The runner's skeleton is a second, deeper hierarchy. |
| [M] Move, rotate, scale each frame with `Time.deltaTime` | `Coin.cs` (every coin) | Bob (translate), spin (rotate), pulse (scale), all scaled by `Time.deltaTime`. |
| [M] Quaternion rotations | `RunnerController.PlaceOnTrack`, `FollowCamera.LateUpdate` | `Quaternion.LookRotation` + `Quaternion.Slerp`; see the gimbal lock paragraph above. |
| [M] Perspective ↔ orthographic / FOV at runtime | `FollowCamera.cs` on `Main Camera` | FOV grows with speed (60°→78°); C toggles an orthographic top-down camera. |
| [M] MVP paragraph | This README | See "Model → View → Projection". |
| [B] Vertex displacement shader | `LavaFlow.shader` on `Track/LavaLeft`, `LavaRight` | Two crossing sine waves move the vertices on the GPU. |
| [B] Manual look-at / follow camera | `FollowCamera.cs` | View basis from cross products, catch-up speed from a dot product; no Cinemachine or LookAt constraint. |

### 3.2 Modeling

| Requirement | Where | Explanation |
|---|---|---|
| [M] Own Blender model (+ .blend) | `Blender/Crate.blend`, `Blender/make_crate.py` → `Assets/KosucuOyunu/Models/Crate.fbx` → `Prefabs/Crate.prefab` | Supply crate made in Blender 5.3: inset panels, bevel modifier, weighted normals (80 vertices). See "Blender model" below. |
| [M] Procedural mesh with the Mesh API | `TrackMeshGenerator.cs` → `Track/Road`, `LavaLeft`, `LavaRight` | A 2D cross-section (road + curbs + walls) is swept along the spline: vertices, triangles, normals, tangents and UVs are written by code. The skinned runner mesh is also generated (`CharacterBuilder.cs`). |
| [M] Own Bézier / spline | `BezierSpline.cs` on `Track` | Cubic Bézier segments evaluated with De Casteljau; an arc-length table gives constant speed. Used for the track mesh, the runner's path, all object placement and the camera. |

### 3.3 Texture mapping

| Requirement | Where | Explanation |
|---|---|---|
| [M] UV-unwrapped, textured Blender model | `Crate.fbx` with `Crate_PBR.mat` | Cube-projected UVs (one 0–1 square per face) made in Blender; Unity material uses albedo, normal and metallic/smoothness maps. |
| [M] PBR material with multiple maps | `Materials/Road_PBR.mat` (albedo, normal, metallic/smoothness, AO), `Crate_PBR.mat` | URP Lit, metallic workflow. |
| [M] Tiling/offset + animated UV | Road UVs: one tile per lane and per 3 m (`TrackMeshGenerator.uvMetresPerTile`); `Ground_Volcanic.mat` tiling; `LavaFlow.shader` | The lava scrolls two noise layers with `uv + speed * _Time.y`. |
| [M] Procedural texture | `ProceduralTextures.cs` | Tileable Perlin / fBm noise (our own implementation) for ground, lava, stone, wood and clouds; checkerboard for curbs and finish line. |
| [M] Skybox + filtering note | `Materials/Sky_Panoramic.mat` (`Textures/Sky_Panoramic.png`, generated) | Equirectangular dusk sky; see "Texture filtering and mip maps". |
| [B] Render Texture | `MinimapCamera` → `Settings/Minimap_RT` → HUD `Minimap` | Orthographic top-down camera rendered into a texture. |

### 3.4 Shading

| Requirement | Where | Explanation |
|---|---|---|
| [M] Two own shaders | `BlinnPhong.shader`, `LavaFlow.shader`, `FresnelHologram.shader`, `ParticleAdditive.shader` | All hand-written HLSL for URP. |
| [M] Own lighting model | `BlinnPhong.shader` (runner, coins, barriers, windmills) | Lambert `max(0, N·L)` + Blinn-Phong `max(0, N·H)^shininess` with `H = normalize(L + V)`, for the main light and all additional lights, plus SH ambient from light probes and realtime shadows. |
| [M] Normal mapping | `BlinnPhong.shader` (TBN matrix), `Road_PBR.mat`, `Crate_PBR.mat`, `Ground_Volcanic.mat` | Normal maps are generated from height fields with central differences. |
| [M] Transparent / emissive | `FresnelHologram.shader` (transparent, finish gate), lava, coin and lamp emission | HDR emission feeds the bloom effect. |
| [B] Fake rim / Fresnel | `BlinnPhong.shader` `_RimColor` | `(1 − N·V)^power` rim light. |
| [B] Flat / Gouraud / per-pixel toggle | F7, `DebugMenu.cs` → global `_KO_ShadingMode` in `BlinnPhong.shader` | Gouraud lights in the vertex shader; flat rebuilds a face normal from `ddx/ddy`; per-pixel uses the normal map. |

### 3.5 Rendering

| Requirement | Where | Explanation |
|---|---|---|
| [M] Directional, point, spot + realtime shadows, tuned bias | `Sun` (directional, soft shadows), `Lamp/LampLight` (point), `Tunnel/TunnelSpot` (spot, soft shadows), windmill lanterns (point) | Sun bias: depth 0.04, normal 0.35 (`GameSceneBuilder.CreateSun`): no acne on the long road, no visible Peter Panning under coins and feet. |
| [M] Baked/mixed lighting, light probes, reflection probe | `Lighting_Game.lighting` (Baked Indirect), `LightProbes`, `ReflectionProbe_Start/Tunnel/Finish` | Sun and lamps are Mixed, static scenery is lightmapped; dynamic objects get bounce light from the probe group. |
| [M] Linear colour, post volume with AA, tonemapping + more | Project Settings (Linear); `PostProcessVolume` (`PostProcess_Profile.asset`); cameras use SMAA | ACES tonemapping, bloom, vignette, colour adjustments. |
| [M] Ray casting | `Shooter.cs` | `Physics.Raycast(camera.ScreenPointToRay(mouse))` breaks the crate under the cursor. |
| [M] Performance, culling | Camera occlusion culling + baked occlusion data, frustum culling, linear fog at 90–380 m, far plane 420 m | WebGL build at 1200×700 in a test browser: 30–36 FPS with all effects on (shown by the F3 panel). Turning shadows (F5) and post-processing (F6) off raises it; the Windows build runs much faster. |
| [B] Debug menu | F3 / F5 / F6 / F7 (`DebugMenu.cs`) | FPS, shadows and post-processing on/off, shading mode. |

### 3.6 Animation & simulation

| Requirement | Where | Explanation |
|---|---|---|
| [M] Keyframe animation with easing | `Animations/Camera_Intro.anim` (`IntroCamera`), `Animations/Doors_Open.anim` (`FinishGate/Doors`) | Keys with zero slope at the ends (ease in / ease out) and smooth tangents in between. Open them in the Animation window. |
| [M] Rigged character, Animator, blend tree | `Character/Runner.prefab`, `Runner.controller` | 15-bone skeleton with a SkinnedMeshRenderer; 1D blend tree Idle (0) → Run (0.5) → Sprint (1) on `Speed`; Jump and Dead states. |
| [M] Physics, collision events | `Crate.prefab` (Rigidbody, `Obstacle.OnCollisionEnter` → thud sound), runner trigger (`RunnerController.OnTriggerEnter` for coins and obstacles), shot crates fall under gravity | |
| [M] Particle system | `DustTrail`, `LavaEmbers` (runner), `CoinSparkle`, `CrateSparks` (`Managers`) | |

### 3.7 Interaction & application

| Requirement | Where | Explanation |
|---|---|---|
| [M] Input System | `GameInput.cs`, `InputSystemUIInputModule` on both EventSystems | Actions and bindings defined in code (keyboard, mouse, gamepad). |
| [M] Start menu, instructions, restart/quit | `MainMenu` scene (`MainMenu.cs`), pause and result panels (`HUD.cs`) | |
| [M] Audio (credited) | `AudioManager.cs`, `Audio/*.wav` | Music and effects are synthesised by `ProceduralAudio.cs`. |

## Blender model

![Crate in Blender](docs/images/blender_crate.png)

The supply crate is the team's own Blender model (`Blender/Crate.blend`). It was built with a short Blender
Python script (`Blender/make_crate.py`, run with `blender -b -P Blender/make_crate.py`) so every step can be repeated:

1. **Polygon modeling:** a 1 m cube in `bmesh`; every face is inset (`inset_individual`, 0.13 m) and the inner
   panel is pushed in by 4.5 cm. This gives a metal frame around recessed wooden panels.
2. **Bevels:** a Bevel modifier (3 cm, 2 segments, angle limit 60°, harden normals) rounds the frame edges,
   and a Weighted Normal modifier keeps the flat faces flat.
3. **UV unwrap:** cube projection, so each face uses the whole 0–1 texture square.
4. **Material:** Principled BSDF with the procedural crate textures; in Unity the same maps are used by `Crate_PBR.mat`.
5. **Export:** FBX to `Assets/KosucuOyunu/Models/Crate.fbx` (80 vertices, 78 faces).

`GameSceneBuilder` uses the FBX for the crate prefab; the shootable crates in the level are this model.

## Team contribution

| Member | Work |
|---|---|
| Onur Kaan Şen | Everything (single-person team): game design, scripts, shaders, procedural assets, scenes, documentation. |

## Credits & licenses

- Engine and packages: Unity 6, Universal Render Pipeline, Input System, TextMesh Pro, uGUI (Unity Companion License).
- Font: Liberation Sans (TextMesh Pro essentials), SIL Open Font License.
- All textures, the sky, the character, its animations and all sounds/music are generated by code in this
  repository (`Assets/KosucuOyunu/Editor`); no third-party art or audio is used.

## AI-tool disclosure

Claude (Anthropic, used through Claude Code) was used as a programming assistant: to restructure the old prototype,
write and explain the C# scripts, HLSL shaders and editor tools, and draft this README.
The student reviewed the generated code and is responsible for explaining every script and shader in the Q&A.
