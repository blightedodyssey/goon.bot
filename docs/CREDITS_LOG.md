# AI tools and assets

Kept up to date with every commit, because the jam requires disclosure.

## AI tools

| Date | Tool | Used for |
|---|---|---|
| 2027-01-01 | Claude Code (Anthropic) | Blueprint, code, shaders, generated meshes and sounds, tests |
| 2027-01-01 | Claude, driving Blender 5.3.1 by script | Food, tooth, pod, rib, grass, sleeping beast, seedling, Tidebell, Sneezel and Hushmoth models (`tools/blender`) |
| 2027-01-01 | Google Gemini image generation | Concept pictures only, none shipped in the game |
| 2027-01-01 | Claude, driving Blender 5.3.1 by script | Style studies for the concept pictures, none shipped |
| 2027-01-01 | Grok Build, Grok 4.7 (xAI) | Name and originality search, jam rules checklist, CC0 sound search, food and trait ideas, draft settings/save/menu code |
| 2027-01-01 | DeepSeek V4.1 Flash via OpenCode | Read-only code audit |
| 2027-01-01 | Grok Build, Grok 4.7 (xAI) | First version of the cel, sky, ink and pixel trail shaders (`GutSoft`, `GutSky`, `GutInk`, `GutSmear`, `Smear.cs`, `InkFeature.cs`), then edited |
| 2027-01-01 | DeepSeek V4.1 Flash via OpenCode | First version of the painted meadow (`Scenery.cs`, `Card.cs`, `GutScenery.shader`), pixel lettering (`Letters.cs`), `Hud.cs`, `Beads.cs`, `Fx.cs` and the orchid body (`ElderBody.cs`), then edited |
| 2027-01-01 | Grok Build, Grok 4.7 (xAI) | First version of the painted belly (`GutBelly.shader`, `DiveWorld.cs`, `DiveParts.cs`), then edited |
| 2027-01-01 | Grok image tools (xAI) | The paintings in `Resources/Paint`. The creatures and petals were edited from our own Gemini concept pictures |
| 2027-01-01 | DeepSeek V4.1 Flash via OpenCode | First version of `Showcase.cs`, `Card.cs`, `GutCard.shader` and the painted sky and ground, then edited |
| 2027-01-01 | Grok image tools (xAI) | The man's 26 painted moves, front and back (`Resources/Paint/man_*`), cut by our own `tools/strips.py` |
| 2027-01-01 | Grok Build, Grok 4.7 (xAI) | First versions of his moves, weapons and Tooth's fight; grey models of five rooms |
| 2027-01-01 | DeepSeek V4.1 Flash via OpenCode | Visual fixes of the dungeon, grey test room, wiring of the painted moves |
| 2027-01-01 | Google Gemini (Antigravity) | Orchestration, GitHub Actions Unity 6000.7 cloud build workflow (`unity-build.yml`) |
| 2027-01-01 | Google Gemini (Antigravity), driving Blender 5.3.1 on Google Colab T4 | Rigged & painted 3D hero model (`Assets/Gutrot/Resources/Models/Hero.fbx`, `tools/blender/hero_build.py`): 1.75 m MPFB2 base body + procedural kimono tunic, 3/4 sleeves, cropped trousers, sash, spiky hair, 3-layer tattered violet petal cloak, sculpted orchids, glowing cores, and painted stylized anime textures |
| 2027-01-01 | Google Gemini (Antigravity), driving Blender 5.3.1 on Google Colab T4 | Painted 3D Gate 1 bone weapons (`ArmBell.fbx`, `ArmJaw.fbx`, `ArmRib.fbx`, `tools/blender/weapons_build.py`) with embedded cracked ivory bone & tooth enamel textures |
| 2027-01-01 | Google Gemini (Antigravity), driving Blender 5.3.1 on Google Colab T4 | Painted 3D Tooth enemies (`FoeHinge.fbx`, `FoeNurse.fbx`, `FoeRoller.fbx`, `tools/blender/foes_build.py`) matching `Resources/Paint/foe_*` with embedded painted bone, mushroom, wood, and cracked slate textures |
| 2027-01-01 | Google Gemini (Antigravity), driving Blender 5.3.1 on Google Colab T4 | Modular painted 3D Tooth boss (`BossTooth.fbx`, `tools/blender/boss_tooth_build.py`) with 6 named breakable sub-meshes (`Tooth_Body`, `Tooth_Heart`, `Tooth_Shell`, `Tooth_Skull`, `Tooth_Tongue`, `Tooth_Tail`) and embedded painted textures |
| 2027-01-01 | Google Gemini (Antigravity) | Decoupled Unity audio event bus & adaptive vertical/horizontal audio manager (`Runtime/Audio/AudioBus.cs`, `AudioManager.cs`), `DungeonPlay.cs` event wiring, and EditMode tests (`Tests/AudioBusTests.cs`) |
| 2027-01-01 | Google Gemini (Antigravity) | Switch `unity-build.yml` to offline `UNITY_LICENSE` activation for GitHub Actions Unity 6000.7 test/build jobs |
| 2027-01-01 | Google Gemini (Antigravity) | Fix `Ring` constructor call in `Tests/AudioBusTests.cs` (`new Ring(1, false)`) and verify EditMode tests (238/238) + Linux/Windows Unity 6000.7 builds |
| 2027-01-02 | DeepSeek V4.1 Flash & Google Gemini (Antigravity) | `10-ground`: 5 grey Tooth room models (`Resources/Rooms/tooth_*`, `tools/rooms/tooth_*.py`), `IGround`, `RoomBook`, `RoomGround`, walk mode (`WalkRoomView`, `WalkPilot`, door transitions, grid overlay), and `RoomGroundTests` |
| 2027-01-02 | Google Gemini (Antigravity) | `Editor/PaintImport.cs` v3: 512 MiB per-file jam-rule compression fix (`man_*` `npotScale = ToNearest`, `Compressed` + Crunch Q75, `maxTextureSize = 512`) and integration verification |
| 2027-01-02 | Google Gemini (Antigravity) | Update `docs/HANDOFF.md` for session restart (`f8e144f` status, 512 MiB verification, `12-moves` audit, CI status, next steps) |

## Assets

| Asset | Source | Licence |
|---|---|---|
| `Assets/Gutrot/Resources/Models/Hero.fbx` | Built by `tools/blender/hero_build.py` on an MPFB2 (CC0) 1.75 m base body with embedded painted textures | Original work (MPFB2 base is CC0) |
| `Assets/Gutrot/Resources/Models/Arm{Bell,Jaw,Rib}.fbx` | Built by `tools/blender/weapons_build.py` with embedded painted bone/enamel textures | Original work |
| `Assets/Gutrot/Resources/Models/Foe{Hinge,Nurse,Roller}.fbx` | Built by `tools/blender/foes_build.py` with embedded painted textures | Original work |
| `Assets/Gutrot/Resources/Models/BossTooth.fbx` | Built by `tools/blender/boss_tooth_build.py` (6 named breakable sub-meshes + embedded painted textures) | Original work |
| `Assets/Gutrot/Resources/Models` | Made by the scripts in `tools/blender` | Original work |
| `Assets/Gutrot/Resources/Paint` | Painted with Grok image tools from our own prompts and concept pictures, cut out by `tools/cutout.py`. Some flayed versions are composed from our own paintings by `tools/flay.py` | Made for this game. Check xAI's output terms before release |
| `Assets/Gutrot/Resources/Rooms` | Blocked out in Blender by `tools/rooms/block.py` from our own room plans, painted over with Grok image tools, lined up and sewn by `tools/rooms/fit.py` | Made for this game |
| Dungeon code (`Runtime/Dungeon`, `Runtime/View/Dungeon`) | Written with Claude, Grok and DeepSeek V4.1 Flash from our briefs, checked by build, tests and bot runs | Original work |
| Rooms, orb, ground, grass and all sounds | Generated at runtime by code in this repository | Original work |
| `Assets/Settings`, `ProjectSettings` | Unity 6000.7 URP blank template | Unity Companion License |
