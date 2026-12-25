# Opening the project in Unity

Unity 6000.5.6f1, URP 17.5. There's nothing to wire up by hand.

## The first time
1. Open the project and let it import. The first import takes a while: every model, icon and sound is new to your machine.
2. `ProjectSetup` then runs once by itself and writes one line to the Console, "Gem TD project setup: ...". It
   - makes `Assets/Settings/Renderer3D.asset` and sets it as the default renderer (the 2D one stays in the list),
   - sets the URP asset to 4x MSAA, HDR, one 2048 shadow map with soft edges, and vertex lighting for lamps,
   - keeps the fog variants of the shaders in builds (the fog is switched on in code, where Unity's automatic stripping can't see it),
   - replaces the template's company name and app identifiers, but only while they still say `DefaultCompany`,
   - sets the app icon, if there's none yet,
   - puts `Assets/Scenes/Game.unity` first in the build list.
3. Open `Assets/Scenes/Game.unity` and press Play.

It leaves `ProjectSettings/GemTDSetup.txt` behind so that it doesn't run again: commit that file with the settings it changed. **Tools > GemTD > Set Up Project** runs it again at any time.

**Before you publish**, choose your own identifier in Project Settings > Player. The one filled in is `com.gemincremental.td`, and a store never lets you change it afterwards.

## If something looks wrong
Run **Tools > GemTD > Check The Look** first. It lists shaders that don't compile, materials or models that lost each other, missing models, and a wrong renderer.

| What you see | Look at |
|---|---|
| Everything is pink | The line for that shader in Check The Look, then the shader itself in `Assets/Resources/Shaders`: its Inspector shows the error. |
| Flat, dark or empty picture, sprites only | The 2D renderer is still the default. Run Set Up Project. |
| Models are plain grey | They came in before their materials. Right-click `Assets/Resources/Art` > Reimport. |
| Models are too pale or too dark, but the right hue | Vertex colours are expected in sRGB (Blender's FBX option "sRGB"). `VertexColour` in `GemTD.hlsl` decodes them. |
| A coloured ball, capsule or box instead of a model | There's no FBX for that id: see the "Resource paths" table in `CONTRACTS.md`. |
| No glow, washed-out colour | Post-processing is off: picture quality is Low, or the Main Camera has it unticked. |
| Fog in the Editor but not in a build | Project Settings > Graphics > Shader Stripping > Fog Modes must be Custom with Exponential Squared ticked. |
| Shadows cut off at the back of the board | Shadow Distance on `Assets/Settings/UniversalRP.asset`. |
| Nothing flashes, sparkles or shakes | Settings: Motion is on Calm, or Picture on Low. |

## Where things are
| To change | Edit |
|---|---|
| A zone's light, fog and sky | `ArtSource/env/palettes.json`, then `make_palette_cs.py` |
| A zone's bloom, contrast and what drifts in the air | `Moods` in `Game/Visual/SceneMood.cs` |
| How gems, metal or stone look | the materials in `Assets/Resources/Art/Materials`, shared by every model. `RoleOf` in `Game/Visual/VisualAssets.cs` says which modelled material gets which. |
| An element's colours in effects | `Game/Visual/ElementStyle.cs` |
| An effect | `Game/Visual/Effects.cs` |
| Import settings for models, icons and splash art | `Assets/Scripts/Editor/ArtImport.cs` (the Inspector's are overwritten) |

## Quality and comfort
`VisualSettings` holds `Quality` (Low, Medium, High), `ReducedMotion` and `Shake`, saved on the device. The settings screen sets the first two ("Picture" and "Motion"). A phone starts on Medium, anything else on High.
Low turns off post-processing, MSAA, soft shadows, trails and air particles, and draws at 80% resolution in a build.

## Checking the shaders without Unity
`python3 ArtSource/visual/check_shaders.py <Packages folder of the Unity Graphics repository>` compiles every pass against the real URP includes, `--all` in every keyword combination. It needs `glslang-tools` and `spirv-tools`.

`Docs/visual/` holds pictures made that way: the game's own shaders cross-compiled to WebGL, with the real zone models and `ZonePalette`, stand-in gems and enemies, and an approximation of URP's bloom and tone mapping. Unity's picture should be close to them, not identical.
