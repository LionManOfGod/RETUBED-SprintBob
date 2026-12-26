# Sprint Bob

A mod for the PC VR version of [RETUBED](https://github.com/TimBuckrue/RETUBED).
Bob your head up and down as you move with the stick, and you run faster. Quick small bobs get you moving well. Jumping in place quickly gets you to top speed.

[Support LionManOfGod on Ko-fi](https://ko-fi.com/lionmanofgod) · [Download](https://github.com/LionManOfGod/RETUBED-SprintBob/releases/latest) · [More of my RETUBED mods](https://github.com/LionManOfGod?tab=repositories&q=RETUBED)

**Unofficial mod.** It does not include the game or its assets, and it does not use the internet.

## What it changes

- **Speed from rhythm and height** — Quick bobbing and bob height each add their own boost. Small quick bobs get the first. Big quick bobs, like jumping in place, get both. The default top speed is 175% of sprint speed, reached at about 28 cm of head travel.
- **No height limit** — Your head can go as far above standing height as you can jump.
- **Set to your height** — It uses the game's own height calibration. Calibrate at startup or in ConfiguR.
- **No stick sprint** — While Sprint Bob is on, clicking the stick does not sprint. Bobbing does. With Max speed at 100% the stick sprints as usual.
- **Direction-only stick** — Past a small deadzone, the stick picks a direction and no longer controls how fast you walk.
- **Settings in the game** — Open ConfiguR and choose the **Sprint Bob** page to turn it on or off, to set the speed boost and the height boost separately, and to change sensitivity, top speed, rise time, slowdown, minimum bob distance and the bob height needed for top speed.

It only affects smooth stick movement on the ground. Teleport, armswinger, jumping and climbing are unchanged. Crouching and holding still gives no lasting boost.

## Install

1. In the RETUBED launcher, make sure BepInEx mods are turned on.
2. Download the zip from [Releases](https://github.com/LionManOfGod/RETUBED-SprintBob/releases/latest). Do not extract it.
3. Close the game, add the zip through the launcher's mod list and press **Play**.

To remove the mod, turn it off or delete it in the mod list.

Turn on **Check for updates automatically** in the launcher to get new versions there. They come from this GitHub page.

## Good to know

- Made for game build v200609 and tested with RETUBED 0.3.2.
- Pressing **F8** clears the height calibration. Hold still for half a second and it measures again.
- The mod was called Survival Bob before 1.7.0. Remove Survival Bob before installing this one, because running both would apply the boost twice.

## Build from source

Place this folder at `ModDev/SprintBob` inside a RETUBED installation with
BepInEx enabled, then run `./Build.ps1` in PowerShell 7. `./Test.ps1` runs the offline checks.

## License

The code is available under the [MIT License](LICENSE).
