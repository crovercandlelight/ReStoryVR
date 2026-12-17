# ReStory VR

**[Download the 0.1.7.89 playtest](https://github.com/crovercandlelight/ReStoryVR/releases/tag/v0.1.7.89)** for ReStory 1.0.046. This hotfix restores VR tool pickup after the game update.

[Download the matching source and verification scripts](https://github.com/crovercandlelight/ReStoryVR/releases/download/v0.1.7.89/ReStoryVR-0.1.7.89-Source.zip) to review the guided installer, VR plugin and controller helper. The [source folder](./source/README.md) on this branch covers 0.1.7.87.

Candlelight’s original code and scripts use [GPL-3.0-only](./LICENSE). The game, artwork and third-party software retain their own terms.

**An unofficial PC VR mod for [ReStory: Chill Electronics Repairs](https://store.steampowered.com/app/3812600/) by Candlelight**

Pick up a phone, turn it over in your hands and find the last screw. Lay out the parts on the mat, brush away the dust and solder the board. When the customer comes back, hand over the repair and collect your pay.

## Before you play

Back up your saves and close the game. Extract [ReStoryVR-0.1.7.89-Guided.zip](https://github.com/crovercandlelight/ReStoryVR/releases/download/v0.1.7.89/ReStoryVR-0.1.7.89-Guided.zip) and follow README.txt. If you already use the mod, run ReStoryVR.exe from the new ZIP, click **Install & save**, then launch through Rai Pal.

You’ll need your own copy of the game and a PC VR headset with motion controllers. Our test setup uses a PICO 4 with SteamVR and Steam Link. Other headsets are unverified.

## At the workbench

| What you want to do | Control |
| --- | --- |
| Carry an item to the mat or counter | Hold grip |
| Start a repair or use a tool | Trigger |
| Rotate the main device | Right stick with no loose part held |
| Fine-tune a loose part’s position | Right stick while holding the part |
| Scroll the item checklist | Point at the board and move the left stick |

## Help us test

[Share your headset results](https://github.com/crovercandlelight/ReStoryVR/issues), including successful tests. Remove personal details from logs and clips. When reporting a bug, include your mod version, headset, VR connection, the device you were repairing and which hand held the tool. Tell us what you expected and what happened. A short clip showing the moment before the problem helps us reproduce it.

## Credits

- **Candlelight** · VR mod development
- **Crover** · Gameplay, testing and community

Mandragora developed ReStory and tinyBuild published it. This independent fan project has no official affiliation with either company. Please direct mod questions to Candlelight. The original game, artwork and soundtrack belong to their respective owners.

Donations are optional and unlock no features or early access. [Support Candlelight on Ko-fi](https://ko-fi.com/crovercandlelight)


## From mouse and keyboard to VR

| In the shop | With motion controllers |
| --- | --- |
| Aim before clicking | Half-pull a trigger to see that hand’s ray. Pull farther to interact. |
| Move around the counter | Use the left stick for small adjustments within the shop. |
| Sit or stand | Click the left stick in shop mode. Click the right stick to recenter in the seat. |
| Switch tool hands | Point at the tool icon with the hand you want to use and tap its trigger. |
| Work on both sides | Hold and rotate the part with one grip while using a tool with the other hand. |
| Arrange small pieces | Hold a loose piece and nudge the right stick for smooth placement. |
| Look straight down | Click the right stick during repair for a bird’s-eye view of the mat and cleaner. Click again to return. |
| Reset the repair piece | Click the left stick during repair to restore its inspection position and angle. |
| Get a hint or go back | Tap X for a mat hint. Hold B to back out through repair screens. |

**Quest 2 testing wanted.** Steam Link supports Quest 2 on PC. We still need headset confirmation for both hands, trigger travel, stick clicks and tool selection. Standalone Quest play is outside this project.

## Preview patch notes · 0.1.7.87

These changes are available in the public playtest.

- The aiming ray now appears over repair components so you can line up a small screw before pulling the trigger. Aim stays under your control.
- The pause guide now hides its Confirm label when you close the menu. We also extended the street artwork along the right window edge.
- The launcher includes ghost hand opacity, ray width and repair tilt settings. **Remove VR mod** backs up the mod and disables the game’s Doorstop loader, including other mods that use it. Launch through Steam for flat play.
- **Paint can temporarily block your entire view.** Pointing the sprayer back at your face coats the view in your selected color. Release the trigger and wait for it to clear before moving.
