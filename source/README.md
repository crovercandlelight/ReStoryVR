# ReStory VR 0.1.7.87 source review

This snapshot covers the guided Windows installer, the VR plugin and its controller helper. It does not cover the older non-guided installer. Use the [guided release](https://github.com/crovercandlelight/ReStoryVR/releases/tag/v0.1.7.87) for comparison.

## What runs

- installer/Product.cs is the compiler input. It includes the public verification key. Review profile detection, file backups, signed update checks, removal and external links here. Removal disables other Doorstop mods in the selected profile too.
- runtime/Bridge.cs starts ReStoryButtons-0187.exe. Its source is ButtonReader.cs plus LayoutVR.cs. It reads SteamVR controller input and sends button masks to the plugin. Inputs.cs also checks desktop focus and keys including F6 and Escape.
- The installer embeds the published signed runtime. Compiling just the installer does not rebuild that runtime. Compare all three components below before deciding whether to run anything.

## Build on Windows x64

Use PowerShell 7, .NET Framework 4.8 and the x64 .NET SDK (tested with 10.0.405). Use a clean copy of this source folder. Set the two paths below to your own game's Managed folder and Rai Pal's ReStory BepInEx folder with UUVR installed. Game libraries and dependencies stay on your PC.

~~~powershell
$managed = 'C:\path\to\Restory_Data\Managed'
$loader = 'C:\path\to\BepInEx'
.\BuildRuntime.ps1 -Managed $managed -BepInEx $loader
~~~

This standalone build omits the pause guide image. To include the original guide and verify the published build, download ReStoryVR-0.1.7.87-Guided.zip and ReStoryVR.update from the release page into this directory. Review the scripts first. These steps read the binaries as data and do not launch the installer or game.

~~~powershell
$reference = .\ExtractForReview.ps1 -Zip .\ReStoryVR-0.1.7.87-Guided.zip -Payload .\ReStoryVR.update
.\BuildRuntime.ps1 -Managed $managed -BepInEx $loader -Guide "$reference\Guide.png"
.\BuildInstaller.ps1 -Payload .\ReStoryVR.update
.\Compare.ps1 -Originals $reference
~~~

ExtractForReview checks the published SHA-256 digests and writes reference files to a new temporary folder. Compare checks every byte except the PE timestamp and module ID at fixed offsets specific to this build. Different SDKs or dependencies can cause mismatches. Investigate any mismatch before use. A match shows correspondence with source, not proof of safety.

The helper's build name is ReStoryButtons.exe. The installer deploys it as ReStoryButtons-0187.exe. Local builds need no private signing key. Never commit build output, game files or extracted resources.
