# Kethane

**This is a continuation of [Kethane](https://github.com/taniwha/Kethane), the resource mod by Majiir that was later kept alive by taniwha.**

Kethane adds a green gas to Kerbal Space Program that is hidden below the surface of planets and moons. Find it from orbit, land on a deposit, drill for it, and turn it into fuel, or burn it directly.

## What you can do

1. **Scan.** Put a detector in a near-polar orbit. It scans a wide track below the vessel, also in time warp and while you are flying something else. The results appear on a hexagonal grid in the map view.
2. **Drill.** Land on a green cell and deploy a drill. Each field has its own name, kind, depth and size. The emptier it gets, the slower you can drill, but it grows back.
3. **Convert.** Make liquid fuel, oxidizer or monopropellant, with xenon as a byproduct in some parts. Or use the Kethane itself in the generator and the turbine.

Drills and converters make up for lost time when you return to a base. An engineer on board makes them work faster.

Kethane is not just a gas in the ground. The fields react to how you drill, and a small team of Kerbals writes in the **logbook** about what you find. Read it with the toolbar button in the Space Center, or from the Kethane window in the map.

## Play styles

Choose one in the difficulty settings. You can change it at any time.

| Play style | Fields |
|---|---|
| Simple | Always give the same, and always grow back |
| Standard | Give less when they get empty; drills have three modes |
| Realistic | Like Standard, but a field that you empty at maximum dies for good |

## Parts

| Kind | Parts |
|---|---|
| Detectors | KE-S210 (low orbit), KE-S110 (high orbit) |
| Drills | KE-X130, KE-X270 |
| Converters | KE-C090, KE-C190 |
| Tanks | KE-TE15, KE-TM30, KE-TL10, KE-TL20, KE-TL40, KE-TL80 |
| Power and propulsion | KE-G35 generator, KE-J65 turbine |
| Other | Kerbal Unreconstitutionator |

The scanning tutorial is in the game's training menu. See [CHANGELOG.md](CHANGELOG.md) for what is new, and read its first section before you update an existing save.

## Requirements

- KSP 1.8 to 1.12.5
- [Module Manager](https://forum.kerbalspaceprogram.com/topic/50533-mm/), for the contracts and the patches of other mods. Everything else works without it.

## Installing

Copy the `Kethane` folder into `GameData` of your KSP folder. Do not move or rename anything in it: the mod warns you if it is in the wrong place.

This repository does not contain the models, textures and sounds. They are only in the download packages of the mod, such as the one of version 0.11.0.

## Building

You need Windows, the .NET SDK, and [GeodesicGrid](https://github.com/taniwha/GeodesicGrid) cloned next to this repository:

```
GitHub\GeodesicGrid
GitHub\Kethane
```

Set the environment variable `KSPDIR` to your KSP folder and run:

```
Plugin\Install.cmd [Debug or Release] [KSP folder]
```

This builds GeodesicGrid, KethaneParticles and Kethane, and installs them with the parts and configs into `GameData\Kethane`. The models, textures and sounds have to be there already. The other ways to build are described in `Plugin\Directory.Build.props`.

## For modders

- **Resources:** a `KethaneResource` node defines a resource with its own deposits and colors. See `Resources/Kethane.cfg`.
- **Fields:** the `ReservoirGenerator` in that node has a `FieldType` node for each kind of field. A `Body` node changes them for one planet or moon.
- **Logbook:** `KethaneStoryChapter` and `KethaneStoryPage` nodes add chapters and pages. See `Story.cfg`.
- **Part modules:** `KethaneDetector`, `KethaneExtractor`, `KethaneConverter` and `KethaneGenerator`. The part configs show how to use them.
- **Translations:** copy the `en-us` nodes in `Localization` and give them the code of your language, such as `de-de`.

## Reporting issues

Open an [issue](https://github.com/Olympic1/Kethane/issues) and describe what you did, what happened and what you expected. Add `KSP.log` from your KSP folder and a list of your other mods.

## Credits

- **Majiir:** the original mod
- **taniwha (Bill Currie):** maintenance up to 0.11.0
- **Keptin and Dani-Sang:** models and textures
- **Olympic1:** this continuation

## License

The plugin, configs and art have different licenses. See [LICENSE.md](LICENSE.md).
