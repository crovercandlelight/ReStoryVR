param([string]$Payload='.\ReStoryVR.update')
$ErrorActionPreference='Stop'
$file=(Resolve-Path -LiteralPath $Payload).Path
if((Get-FileHash $file).Hash -ne 'A682C8855BAACDAE4DBFDCF9CE5A4924DB3D3C41CCC61F11602C7B1F7A129FAE'){throw 'Wrong payload'}
Push-Location $PSScriptRoot
try{
$fx="$env:windir/Microsoft.NET/Framework64/v4.0.30319"
$refs='mscorlib','System','System.Core','System.Xml','System.Windows.Forms','System.Drawing','System.IO.Compression'|ForEach-Object {"/r:$fx/$_.dll"}
dotnet "$env:ProgramFiles/dotnet/sdk/$(dotnet --version)/Roslyn/bincore/csc.dll" /nologo /nostdlib $refs /target:winexe /platform:x64 /optimize+ /deterministic+ /out:ReStoryVR-Setup.exe "/resource:$file,bundle" /resource:vr.cfg,vr Workshop.cs Setup.cs
if($LASTEXITCODE){throw "Compile failure"}
}finally{Pop-Location}




