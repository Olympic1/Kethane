# Changelog

Changes that matter to players come first; changes for modders and developers are at the end of each version.

## 0.12.0 (in development)

By Olympic1, 2026. For KSP 1.8 to 1.12.5, all changes since 0.11.0.

### Before you update an existing save

- Your deposits stay where they are, with what is left in them. They get a name and grow back from now on. Only new games get the new kinds of fields.
- Many parts moved to another tech node. In a career they may be locked, or have to be bought again.
- Vessels in flight keep the tank contents they were launched with. Some parts have a slightly different size: there may be small gaps or overlaps.
- A KE-J65 turbine that is already in flight loses its saved engine state (it may have to be activated again).
- The resource map is now hidden until you switch it on or start scanning.

### Added

- **Unique fields:** Kethane now comes in shallow pockets, deep reservoirs, seabed fields, polar fields and active springs. Each kind has its own terrain, size, depth and contents, and each field has its own shape and name. The fields are spread over the whole body, and a kind without suitable terrain is rare or missing there. The map shows the name and kind of a scanned field.
- **Living fields:** a field grows back after drilling, fastest when it is about half full. An active spring takes about 20 Kerbin days (of 6 hours) from 10% to 90%, a deep reservoir 120. The deposits of an existing game also grow back, in 80 days, and get a name.
- **Health and pressure:** the less a field holds, the slower you can drill. The map and the right-click menu of a drill show whether a field is flourishing, stable, stressed or dormant, and how full it is.
- **Drill modes**, in the right-click menu and with action groups:

  | Mode | Speed | Power | Keeps the field at |
  |---|---|---|---|
  | Careful | 60% | 50% | 50% |
  | Normal | 100% | 100% | 10% |
  | Maximum | 130% | 200% | nothing |

  At its limit a drill only takes what grows back, and uses less power.
- **More about each field:** under the mouse, the map also shows what a field holds when it is full, how deep it is and how long it takes to recover.
- **Estimates:** in the Standard and Realistic play styles a scan only gives an estimate of what a field holds, such as "800,000 to 2,000,000". Its depth is not known yet either. Fields that you have already drilled in an existing game are known.
- **Test drilling** finds out what a field really holds and how deep it is. Use "Start Test Drilling" in the right-click menu of a deployed drill, or an action group. It takes an hour, less with an engineer or more drills, uses the normal power and gives no Kethane. It also continues while you are away.
- **Samples:** a test also gives a sample of the gas, as a normal science experiment for each kind of field on each planet or moon. Transmit it from the drill, or let a Kerbal collect it: a sample that you bring back is worth more. "Take Sample" in the right-click menu of a deployed drill takes another one from a field that has been tested. In the Simple play style it never needs a test.
- **List of fields:** the new "Fields" button in the Kethane window of the map lists the fields that you have found on a planet or moon. You can sort it and show one kind of field. Click on a field to see where it is.
- **Forecast** in the right-click menu of a drill: where the field is going to with the current drill modes, and how long that takes.
- **Play style** in the difficulty settings, which you can change at any time:
  - Simple: scan, find and drill, without estimates, pressure or drill modes.
  - Standard: the default, also for existing games.
  - Realistic: a deployed drill first tests an unknown field by itself, and only then gives Kethane. A field that you empty at maximum dies for good. You get a warning first, and it never happens while you are away. In the other play styles such a field still grows, but it is dead again once you return to Realistic.
- **Logbook:** a small team of Kerbals writes about what you find. A new page comes as a message, which you can switch off in the difficulty settings. The new "Logbook" button in the Kethane window of the map shows how many pages are new, and the hexagon of the toolbar button lights up green until you have opened the logbook. In the Space Center the toolbar button opens the logbook directly, and closes it again. The logbook has all pages that you have found, and tells how many there are in each chapter. What you did before in an existing game also counts. There is at least an hour of game time between two pages. Some pages mention the field and the planet or moon where you found them.
- **Work continues while you are away:** drills, converters and the generator make up for the time that their vessel was out of range, as the stock equipment does. This counts with what is left in the field, its growth and pressure, the room in the tanks, the batteries, solar panels (day and night) and generators, and the cooling of the KE-C190. A message shows what was made. It starts counting from your first visit with this version. The equipment starts a moment after you arrive, because it makes up for that time first.
- Deployed drills can be stopped and started without retracting them, in the right-click menu and with action groups. A stopped drill uses no power.
- The Kethane window shows how much of the planet or moon in the map you have scanned.
- **Engineer bonus:** an engineer on board makes drills and converters work 5% (no stars) to 30% (five stars) faster. A converter does not use more electric charge for it. Unlike the stock equipment, there is no penalty without an engineer.
- **Status in the right-click menu:**
  - Drills show why they do not work ("No Ground Contact", "No Deposit", "Insufficient Power", "Tanks Full") and their current extraction rate.
  - Converters show how fast they run, whether they are cooling down, and which resource is missing or full.
  - The generator shows whether it is running, idle or out of Kethane.
- The controls of drills, converters, detectors and the generator are grouped in the right-click menu.
- Kethane can be jettisoned from the tanks, and drained with the stock drain valve.
- Parts up to 1.25 m can be moved with EVA construction. The KE-TE15, KE-X130, KE-S210 and the Kerbal Unreconstitutionator also fit in an inventory.
- The stock engineer's report knows what the Kethane parts consume.
- Contracts that ask for an engineer with resource converters now count the Kethane converters too.
- All texts of the parts, menus, windows and the tutorial can be translated. Only English is included for now.
- Search tags in the editor. The tanks, generator and turbine moved to the matching stock categories.

### Changed

#### Scanning

- Detectors scan a wide track instead of only the cell right below them. The track gets wider with altitude. 90% of Kerbin takes about 2 to 3 days in a good polar orbit; it used to be 1 to 2 weeks.
- Time warp no longer leaves gaps in the scanned track.
- The KE-S110 covers the widest track from a high orbit, the KE-S210 works best in a low one. The right-click menu shows the current scan width and the best altitude for the body you are at.

#### Map and toolbar

- The toolbar window has the stock look. It can also switch the scan tone on and off. It has a Close button, remembers its position, and keeps clicks away from the map behind it.
- The resource map starts hidden, like the stock one. It appears when you activate a detector and disappears when you deactivate it; turn this off with "Show map when scanning starts".
- The map shows for the deposits of an existing game how full each one is, instead of how much it holds.
- The window closes when you go to another scene.
- The toolbar button is only there in map view, the tracking station and the Space Center, where it opens the logbook. It no longer appears in the main menu, where it did nothing.

#### Balance

- Costs, masses and tech nodes now follow comparable stock parts. The unlock cost used to be 50 for every part.
- Tank contents match the size of the models, with the same ratio between empty and full mass as stock tanks (the small KE-TE15 is a bit heavier). The larger the tank, the more it holds for its size.
- The tanks unlock from small to large, along with the equipment that needs them.

| Part | Tech node | Unlock cost | Cost | Mass (t) | Kethane |
|---|---|---|---|---|---|
| KE-TE15 tank | precisionEngineering → spaceExploration | 500 | 175 → 50 | 0.1 → 0.015 | 150 → 50 |
| KE-TM30 tank | generalConstruction → specializedConstruction | 1600 | 710 → 400 | 0.25 → 0.21 | 1000 → 840 |
| KE-TL10 tank | fuelSystems → advFuelSystems | 3200 | 1520 → 500 | 0.625 → 0.34 | 2000 → 1360 |
| KE-TL20 tank | fuelSystems → advMetalworks | 5600 | 2990 → 1300 | 1 → 0.9 | 4000 → 3600 |
| KE-TL40 tank | heavierRocketry → largeVolumeContainment | 10000 | 5880 → 2300 | 1.75 → 1.65 | 8000 → 6600 |
| KE-TL80 tank | heavierRocketry → advScienceTech | 20000 | 11560 → 4450 | 3.25 → 3.3 | 16000 → 13200 |
| KE-X130 drill | advConstruction → specializedConstruction | 4500 | 2350 → 1500 | 1 → 0.5 | |
| KE-X270 drill | advMetalworks | 15000 | 6450 → 5000 | 4 → 2 | |
| KE-C090 converter | fuelSystems → advFuelSystems | 6000 | 2150 → 2000 | 0.5 → 1 | |
| KE-C190 converter | veryHeavyRocketry → advScienceTech | 22000 | 11350 → 9000 | 2 → 3 | |
| KE-G35 generator | experimentalElectrics → specializedElectrics | 14000 | 1900 → 4800 | 0.3 → 0.75 | |
| KE-S210 detector | scienceTech → advExploration | 2400 | 850 → 800 | 0.075 | |
| KE-S110 detector | electronics → scienceTech | 6000 | 2400 → 2000 | 0.5 → 0.3 | |
| KE-J65 turbine | aerospaceTech → hypersonicFlight | 24000 | 4890 → 5500 | 1.75 → 2 | |
| Kerbal Unreconstitutionator | spaceExploration | 666 | 666 | 0.03 | |

- **KE-C190 converter:** makes rocket fuel at a lower rate, from 40 Kethane/s (was 215) and 80 electric charge/s (was 165). Air no longer cools it about 100 times too much: it runs at about 54% of its full speed on Duna, as in space, at 80% at sea level on Laythe, and almost at full speed at sea level on Kerbin.
- **KE-G35 generator:** its fan now turns fast in air like that of Kerbin and Laythe, where it almost stood still. In air the generator burns more Kethane than before, but still less than in space: 0.33/s at sea level on Kerbin (was 0.25), and about 0.5/s on Duna (was 0.25). It gives the same power.
- **KE-J65 turbine:**
  - Thrust depends on speed and air density. It is much weaker in thin air, and fades out toward Mach 3.
  - It burns about four times as much Kethane at full thrust. Intake air used to count as fuel, which made it far too efficient.
  - The air intake takes more at higher speed, like the stock intakes. The engine no longer cuts out because it gets too little air at high speed, and can start again without slowing down first. It still works without oxygen, but no longer under water.
  - It makes 5 electric charge per second at full thrust, like the stock Whiplash (was 1.8).
  - It produces less heat, and uses the newer stock engine effects.
- The KE-TM30 tank is no longer nearly indestructible: crash tolerance 70 → 6 m/s.
- The Kerbal Unreconstitutionator gives 25 Kethane per Kerbal (was 150): about the mass of the Kerbal, without the equipment.

#### Size and attachment

- The KE-TL tanks are now 2.5 m wide, like the stock parts (was 2.58 m), and 3% shorter. On vessels that already exist there may be a small gap above and below the tank.
- The KE-C190 converter is now 2.5 m wide (was 2.45 m), and 2% taller. On vessels that already exist it may overlap the parts above and below it a little.
- The KE-TM30 tank (was 1.245 m), the KE-G35 generator (was 1.24 m) and the top edge of the KE-J65 turbine (was 1.256 m) are now exactly 1.25 m wide.
- The KE-X130 and KE-X270 drills and the side of the KE-TM30 tank no longer sink too deep into the part that you attach them to. Parts on vessels that already exist stay where they are.
- The KE-S210 detector no longer leaves a gap at its edges on a 1.25 m tank, and is now listed as a 0.625 m part. The KE-S110 detector no longer floats just above the part below it.

### Fixed

#### Scanning and map

- Detectors now work with the "Infinite Electricity" cheat.
- Detectors no longer drain or charge batteries that you locked.
- A scanning vessel that you fly away from keeps using and charging its own batteries. They used to stay as they were when it went out of range.
- Solar panels of a scanning vessel far away work according to its place in the sun. They gave nothing for good if you had left the vessel in the shadow.
- The overlay shows the current contents of the deposits, also while it is open.
- The KE-S110 no longer turns the wrong way around when it passes its starting direction.
- Opening KerbNet or the map no longer gives errors when a resource or body is unknown.
- The Kethane button in KerbNet shows its own name instead of "ModeName".
- The scan tone setting is saved when you quit the game.
- The scanning tutorial no longer slows the game down by counting every cell in every frame.

#### Drills

- A drill takes Kethane from the cell under the drill itself, not from the one under the middle of the vessel.
- A drill that was saved while deployed keeps turning after loading.
- The gas effect works for every resource a drill can extract, not only for Kethane.
- An empty deposit no longer gives off gas.

#### Converters and generator

- Converters now work with the "Infinite Electricity" cheat when the batteries are empty.
- Converters and the generator use no resources with the "Infinite Propellant" cheat.
- The generator's exhaust is back; it caused an error in every frame.
- The generator no longer breaks on a vessel without batteries.
- The generator reacts immediately to time warp, and no longer burns Kethane for charge that does not fit in the batteries.
- The heat sinks of the KE-C190 use the temperature of their own planet or moon and their real orientation, and no longer start at absolute zero.

#### Particles

- Particles no longer keep building up pressure, which pushed them away harder and harder.
- Particles spread to all sides instead of always to the same side.
- Drilling effects stop when the drill is destroyed, move along with the vessel, and stay above the ground in every direction.

#### Other

- The settings moved to `GameData/Kethane/PluginData/settings.cfg`; your current file is moved along. Changing a setting no longer makes ModuleManager apply all patches again at the next start.
- Settings and configs are read correctly on computers that use a decimal comma.
- A missing tutorials folder no longer causes an error at startup.
- Warnings about a wrong installation or incompatible mods appear in the middle of the screen.
- Fewer needless messages in the log.
- The search and the advanced filters of the editor no longer show the old KE-X130 drill and KE-TM30 tank, which are only there for old saves and craft files.

### For modders and developers

- `ReservoirGenerator` is a new generator with a `FieldType` node for each kind of field. A `Body` node can change the kinds for one planet or moon, or add its own. Kethane uses it instead of `LegacyResourceGenerator`, which still works; patches for the generator of Kethane need an update.
- `RecoveryDays` is new, in a `FieldType` or in the `Generator` node of `LegacyResourceGenerator`: the days on Kerbin (of 6 hours) to grow from 10% to 90%. 0 turns growing off. Deposits with `CanReplenish` never really replenished. Now they grow in this way too, in about the time that their half-life settings give.
- `KethaneStoryChapter` and `KethaneStoryPage` nodes add chapters and pages to the logbook: see `Story.cfg`. `[Body]` and `[Field]` in a text become the names of the place where the page was found.
- `IResourceGenerator` and `IBodyResources` are now in the namespace `Kethane.Deposits.Generators`. A plugin with its own generator has to be built again.
- `OrthogonalIntake` took in 1000 times too much, because it mixed up kilograms and tons. Its flow rates are in m³/s; a part from another mod that uses it needs higher ones.
- The Kethane and KIntakeAir resources have the newer stock fields, such as display name, abbreviation, heat capacity and drain settings. Density and price are unchanged. The abbreviation of Kethane is KH4. The `volume` of KIntakeAir is 1000: one unit is 1 m³.
- `KethaneDetector` has a new field `FieldOfView`, in degrees. Detectors without it only scan the cell right below them, as before.
- `KethaneExtractor` and `KethaneConverter` have a new field `SpecialistBonus`: the extra speed per engineer level, 0.05 by default. Set it to 0 to turn the bonus off.
- The texts are in `GameData/Kethane/Localization`. To add a language, copy the `en-us` node and give it the code of a language that KSP supports, such as `de-de`.
- All parts use `MODEL` nodes with `rescaleFactor = 1`, and their attach nodes are in meters. Some parts have a slightly different size, see "Size and attachment".
- `KethaneDetectorAnimator` no longer needs `PartTransform`: it finds `BaseTransform` anywhere in the model.
- The turbine uses `ModuleEnginesFX` instead of `ModuleEngines`; patches for it may need an update.
- The drills use the emitter format of the new particle system. Several particle settings that were ignored or mixed up now work, including `lifetimeLoss`, `size` and `outside`.
- `Kethane.version` is new, for KSP-AVC and CKAN. The build reads the version from it.
- The build uses SDK-style projects on .NET Framework 4.8.1 and only runs on Windows. The makefiles are gone; `Plugin/Install.cmd` builds and installs everything at once, and `Plugin/Directory.Build.props` has the details.

## 0.11.0

By Bill Currie (taniwha), 2022.

- Works with KSP 1.8 to 1.12.
- New particle system for the drilling effects, in its own DLL so that other mods can use it. Unity had removed support for the old one.
- Station contracts no longer ask for drills.
- The old drills are properly hidden in the editor.
- The overlay in the main menu waits for Kopernicus when that is installed.
- One asset bundle for all platforms.

## 0.10.3 and older

See the [commit history](https://github.com/taniwha/Kethane/commits/master).
