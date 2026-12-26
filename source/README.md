# Build ReStory VR 0.1.8.0

Use Windows x64, PowerShell 7, .NET Framework 4.8 and .NET SDK 10.0.405.
In the extracted source directory with the Guided ZIP and ReStoryVR.update from the same release, run the commands below. Set $managed to your Restory_Data\Managed folder and $loader to CandlelightVR\BepInEx or your existing BepInEx folder with UUVR.

~~~powershell
$originals = .\ExtractForReview.ps1 -Zip .\ReStoryVR-0.1.8.0-Guided.zip -Payload .\ReStoryVR.update
.\BuildRuntime.ps1 -Managed $managed -BepInEx $loader -Guide "$originals\Guide.png"
.\Build.ps1 -Payload .\ReStoryVR.update
.\Compare.ps1 -Originals $originals
~~~
Compare checks the exact SHA-256 of all three binaries. Use the same SDK and game references for a reproducible build. The official installer embeds the signed release payload. BuildRuntime compiles the mod separately and does not sign it. The guide image is extracted for local comparison. For an independent plugin build omit -Guide to skip the image. Game files, third-party dependencies and artwork are outside the code license.

