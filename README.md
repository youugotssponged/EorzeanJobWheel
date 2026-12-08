# Eorzean Job Wheel

Can't decide what to play? Spin the wheel and let it pick one of your jobs.

A Dalamud plugin for FINAL FANTASY XIV that puts your jobs on a spinning wheel, lands on one at random, and can switch you straight into that job's gearset.

![Eorzean Job Wheel](EorzeanJobWheel/images/icon.png)

## Features

- **A wheel of your jobs**: every combat job, coloured by role, with its job icon.
- **Choose what's on the wheel**: tick jobs on or off individually or by role, and see each job's level beside it.
- **Only unlocked jobs**: optionally leave off jobs your character hasn't unlocked yet.
- **Limited jobs**: optionally include Blue Mage.
- **Automatic gearset switching**: when the wheel stops, it changes into your gearset for that job (the highest item level one if you have several). It won't try during combat, duties, cutscenes, crafting or gathering.
- **Tension**: the wheel slows down and teeters on the edge of a job before deciding. Choose Calm, Normal or Dramatic, or turn the teeter off.
- **Jumble**: shuffle the order of the jobs on the wheel.

Every job on the wheel has the same chance of being picked. The winner is chosen when you press Spin; the animation only decides how it gets there.

## Installing

Once the plugin is available in the official Dalamud repository:

1. Type `/xlplugins` in chat to open the plugin installer.
2. Search for **Eorzean Job Wheel** and click **Install**.
3. Type `/jobwheel` to open the wheel.

While the plugin is in testing, enable **Get plugin testing builds** in `/xlsettings` > Experimental to see it in the installer.

## Commands

| Command | What it does |
|---|---|
| `/jobwheel` | Open the wheel |
| `/jobwheel config` | Open settings |

The wheel and settings can also be opened from the plugin's entry in `/xlplugins`.

## Settings

| Setting | Default |
|---|---|
| Only include unlocked jobs | On |
| Include limited jobs (Blue Mage) | Off |
| Switch to the job's gearset when the wheel stops | On |
| Spin time | 5 seconds |
| Teeter on the edge before stopping | On |
| Tension | Normal |

## Troubleshooting

| Problem | Fix |
|---|---|
| The wheel is empty | Log in to a character, or tick some jobs in `/jobwheel config`. With "Only include unlocked jobs" on, jobs you haven't unlocked are left off. |
| "You have no gearset for …" | Save a gearset for that job in the game's Gear Set menu. |
| "Can't change gearset right now" | The game doesn't allow gearset changes in combat, duties, cutscenes, crafting or gathering. Change job manually once you're free. |
| Job levels look wrong | Click **Refresh levels** in settings. Levels also refresh when you log in and each time you spin. |

## Building

1. Install XIVLauncher and a recent .NET SDK, and run the game with Dalamud at least once.
2. Open `EorzeanJobWheel.slnx` in Visual Studio or Rider, or run `dotnet build`.
3. The plugin is built to `EorzeanJobWheel/bin/x64/Debug/EorzeanJobWheel.dll`.
4. In game, open `/xlsettings` > Experimental and add the full path to that dll under Dev Plugin Locations.
5. Enable the plugin from `/xlplugins` > Dev Tools > Installed Dev Plugins.

## License

[AGPL-3.0](LICENSE.md)
