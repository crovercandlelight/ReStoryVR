param([Parameter(Mandatory)] [string]$Originals)
$ErrorActionPreference='Stop'
# Offsets specific to the 0.1.7.87 Windows builds with SDK 10.0.405.
function Compare-Release($path,$idOffset){
 $name=Split-Path $path -Leaf
 $a=[IO.File]::ReadAllBytes((Join-Path $Originals $name))
 $b=[IO.File]::ReadAllBytes((Join-Path $PSScriptRoot $path))
 foreach($buffer in @($a,$b)){
  [Array]::Clear($buffer,0x88,4)
  [Array]::Clear($buffer,$idOffset,16)
 }
 if([Convert]::ToBase64String($a) -cne [Convert]::ToBase64String($b)){throw "Mismatch: $name"}
 "Matched excluding timestamp and module ID: $name"
}
Compare-Release 'installer/ReStoryVR.exe' 0x627c
Compare-Release 'runtime/ReStoryVR.dll' 0x2be40
Compare-Release 'runtime/ReStoryButtons.exe' 0x1cc0
