# ReStory VR

A free, unofficial PC VR mod by Candlelight for [ReStory: Chill Electronics Repairs](https://store.steampowered.com/app/3812600/). Take a phone apart, clean the contacts and solder the board with motion controllers.

**[Download the latest release](https://github.com/crovercandlelight/ReStoryVR/releases/latest)** and choose the **Guided.zip** asset. The installer includes the mod and fetches the required loaders. You can leave the source and update files on GitHub.

## Install or update

You'll need the Steam game, Windows x64, SteamVR in the default Steam folder, a PC VR headset with motion controllers and internet access to GitHub. Our test setup is a PICO 4 with Steam Link. Other headsets are unverified.

1. Close ReStory. Extract the Guided ZIP into a separate folder.
2. Open **ReStoryVR-Setup.exe** and check the game folder.
3. Click **Install / Update VR**. A clean installation downloads and checks [BepInEx](https://github.com/BepInEx/BepInEx) and [UUVR](https://github.com/Raicuparta/uuvr).
4. Start SteamVR, then click **Play VR**.

To return to flat play, close the game and click **Uninstall VR** in setup. Standalone removal keeps a disabled backup in the game folder and leaves your saves alone. Back up your saves before modding as a precaution. If setup detects a supported Rai Pal profile, keep using Rai Pal to launch and manage it. Avoid mixing loaders.

## At the workbench

| Action | Control |
| --- | --- |
| Aim or use a tool | Half-pull the trigger to aim, then pull fully to use |
| Pick a tool | Select its icon with the hand you want to use |
| Move and rotate a part | Hold grip and turn your wrist. The other hand can keep working |
| Rotate the device or fine-tune placement | Move the right stick with empty hands or while holding a part |
| Look down over the mat | Click the right stick during repairs |
| Scroll the checklist | Point at the board and move the left stick |
| Slide the automatic cleaner or toggle power | Press A on its body or power button |
| Transfer a part to or from the cleaner | Grip or trigger |

Spraying paint at your face can temporarily cover your view. Release the trigger and wait for it to clear before moving.

## Source and feedback

For the exact code behind a build, download the matching **Source.zip** and **ReStoryVR.update** from [Releases](https://github.com/crovercandlelight/ReStoryVR/releases). Follow the README inside the source archive to rebuild and compare the installer, plugin and controller helper. The repository's automatic source archives may contain older code.

[Report an issue](https://github.com/crovercandlelight/ReStoryVR/issues) with your mod version, game version, headset, connection and steps to reproduce it. [Support Candlelight on Ko-fi](https://ko-fi.com/crovercandlelight).

Candlelight's original code and scripts use [GPL-3.0-only](./LICENSE). The game, artwork and third-party software retain their own terms.
