# Moth Character Mod

**Casualties: Unknown** · [Русский](README.ru.md) · [Credits](#credits)

<img src="./Moth Character Mod/assets/motthew/Head/experimentHead.png" alt="Moth" width="120">

**Moth** is a fourth playable character for Casualties: Unknown. You can select Moth in single-player or in a Casualties: Together lobby. Moth has custom body sprites, facial expressions, a selection portrait, and health-panel art with injury overlays. Your character choice carries over when you resume a run.

## Playing as Moth

| Trait | How it works |
| --- | --- |
| Double jump and glide | Press Jump again in midair for a second boost. Hold Jump while falling to glide. Carrying too much increases stamina use, and heavy overload disables gliding. |
| Soaked wings | Double jump and glide return once your wings dry. Moth dries faster. |
| Night vision | You can see better in the dark, and nearby lights reach farther. |
| Unusual diet | Drag eligible clothing, cloth goods, or foliage onto **Bite**. Some regular foods make Moth vomit. You can change the button’s position and size in the **MothCharMod** settings tab. |
| Insulation and fragility | Moth cools down and warms up more slowly, has a smaller blood reserve, and takes more limb damage from falls and collisions. |

Starting skills are **STR 9 · RES 6 · INT 9**. Moth earns 20% less STR and INT experience.

## Installation

1. Install the full game, [BepInEx 5 x64](https://github.com/BepInEx/BepInEx/releases), and [CUCoreLib](https://github.com/jimmyking9999999/CUCoreLib/releases). The development setup uses game version **1.0.2**, BepInEx **5.4.23.6**, and CUCoreLib **1.1.0**.
2. Put `MothCharacterMod.dll` in the game’s `BepInEx/plugins/MothCharacterMod/` folder. The DLL contains the sprites.
3. Launch the game and select **Moth** on the character selection screen.

For co-op, install [Casualties: Together](https://github.com/creaturefeaturelarry/casualties-together) and use matching versions of Moth Character Mod and CUCoreLib on the host and all clients. The Together integration was developed against **5.5.2**.

## Building from source

You’ll need the .NET SDK, a local game installation with the dependencies, and the PNGs in `Moth Character Mod/assets/motthew/`. Set `ManualBaseGamePath` in [vars.targets](vars.targets) to your game folder, then run this from the repository root:

```powershell
dotnet build .\MothCharacterMod.sln -c Release
```

The build writes the DLL to `Moth Character Mod/bin/Release/net48/` and copies the DLL to the game’s plugin folder.

## CREDITS

- Motthew by **beebigirl**. [Original skin](https://skin.cat-bot.de/?skinid=163)
- Motthew WoundView by **shararook_**, with lightly edited hands from default Expie. [Original WoundView](https://skin.cat-bot.de/wounds?skinid=1093)
