param([Parameter(Mandatory)] [string]$Payload)
$ErrorActionPreference='Stop'
$file=(Resolve-Path -LiteralPath $Payload).Path
if((Get-FileHash -LiteralPath $file).Hash -ne '46F346594EEE5E807F9598CB28ED5416F8145A3C3CBB0BB6E316B499A6482B7F'){throw 'Use the official v0.1.7.87 ReStoryVR.update'}
Push-Location "$PSScriptRoot/installer"
try {
$fx="$env:windir/Microsoft.NET/Framework64/v4.0.30319"
dotnet "$env:ProgramFiles/dotnet/sdk/$(dotnet --version)/Roslyn/bincore/csc.dll" /nologo /nostdlib "/r:$fx/mscorlib.dll" "/r:$fx/System.dll" "/r:$fx/System.Core.dll" "/r:$fx/System.Xml.dll" /target:winexe /optimize+ /out:ReStoryVR.exe "/resource:$file,bundle" "/r:$fx/System.Windows.Forms.dll" "/r:$fx/System.Drawing.dll" Product.cs
if($LASTEXITCODE){throw 'Launcher failed'}
} finally {Pop-Location}
