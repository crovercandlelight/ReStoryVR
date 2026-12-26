param([Parameter(Mandatory)] [string]$Managed,[Parameter(Mandatory)] [string]$BepInEx,[string]$Guide)
$ErrorActionPreference='Stop'
$m=(Resolve-Path -LiteralPath $Managed).Path
$b=(Resolve-Path -LiteralPath $BepInEx).Path
$asset=@()
if($Guide){$asset=@("/resource:$((Resolve-Path -LiteralPath $Guide).Path),Candlelight.Repair.png")}
Push-Location "$PSScriptRoot/runtime"
try {
$refs=@('mscorlib','System','System.Core','netstandard','UnityEngine','UnityEngine.CoreModule','UnityEngine.ImageConversionModule','UnityEngine.XRModule','UnityEngine.VRModule','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.TextRenderingModule','UnityEngine.IMGUIModule','UnityEngine.InputLegacyModule','Unity.InputSystem','UnityEngine.PhysicsModule','UnityEngine.ParticleSystemModule') | ForEach-Object {"/reference:$m\$_.dll"}
$refs+="/reference:$b\core\BepInEx.dll"
$refs+="/reference:$b\core\0Harmony.dll"
$compiler=Join-Path "$env:ProgramFiles\dotnet\sdk" "$(dotnet --version)\Roslyn\bincore\csc.dll"
$refs+="/reference:$b\plugins\uuvr-mono-modern\Uuvr.XR.OpenVR.dll"
dotnet $compiler /noconfig /nostdlib /target:library /optimize+ /deterministic+ @asset /out:ReStoryVR.dll Guide.cs @refs LayoutVR.cs Calibration.cs Inputs.cs Shop.cs RaySettings.cs ControllerInput.cs Hold.cs Bridge.cs Pointer.cs Actions.cs Bin.cs Precision.cs Context.cs Desk.cs Bench.cs Repair.cs Feedback.cs Hover.cs Tools.cs AssemblyVR.cs Dock.cs Destinations.cs Station.cs Comfort.cs ShopUI.cs Reading.cs Access.cs Polish.cs Workshop.cs Hands.cs Detail.cs Stickers.cs Finish.cs Purchases.cs Manipulation.cs
if($LASTEXITCODE){throw "Compile failed"}
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
dotnet $compiler /noconfig /nostdlib /target:exe /platform:x64 /optimize+ /deterministic+ /out:ReStoryButtons.exe "/reference:$fx\mscorlib.dll" "/reference:$fx\System.dll" "/reference:$fx\System.Core.dll" "/reference:$b\plugins\uuvr-mono-modern\Uuvr.XR.OpenVR.dll" LayoutVR.cs ButtonReader.cs
if($LASTEXITCODE){throw 'Helper compile failed'}
} finally {Pop-Location}


