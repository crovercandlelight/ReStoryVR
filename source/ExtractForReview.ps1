param([Parameter(Mandatory)] [string]$Zip,[Parameter(Mandatory)] [string]$Payload)
$ErrorActionPreference='Stop'
if((Get-FileHash -LiteralPath $Zip).Hash -ne '5D4F56B4F0F8986A516504CD9866BAF3CDA4558193BE853BC89A2662AF2E5066'){throw 'Wrong guided ZIP'}
if((Get-FileHash -LiteralPath $Payload).Hash -ne 'A682C8855BAACDAE4DBFDCF9CE5A4924DB3D3C41CCC61F11602C7B1F7A129FAE'){throw 'Wrong update file'}
$work=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("ReStory-review-"+[guid]::NewGuid()))
Expand-Archive -LiteralPath $Zip -DestinationPath $work.FullName -Force
$parts=(Get-Content -LiteralPath $Payload -Raw).Split('|')
$plugin=[Convert]::FromBase64String($parts[1])
[IO.File]::WriteAllBytes("$work/ReStoryVR.dll",$plugin)
[IO.File]::WriteAllBytes("$work/ReStoryButtons.exe",[Convert]::FromBase64String($parts[2]))
# Recover only the exact guide embedded in this pinned version. Never execute the binaries.
$hex=[BitConverter]::ToString($plugin)
$start=$hex.IndexOf('89-50-4E-47-0D-0A-1A-0A',[StringComparison]::Ordinal)
if($start -lt 0){throw 'Missing guide'}
$offset=[int]($start/3)
$size=[BitConverter]::ToInt32($plugin,$offset-4)
if($size -le 0 -or $offset+$size -gt $plugin.Length){throw 'Bad resource length'}
[IO.File]::WriteAllBytes("$work/Guide.png",[byte[]]$plugin[$offset..($offset+$size-1)])
if((Get-FileHash "$work/Guide.png").Hash -ne '0A09FDCC3227E05A63CE0191C3886D79DAAC4F477116F63B7FBF4A3295BFE6F8'){throw 'Guide mismatch'}
$work.FullName





