param([Parameter(Mandatory)] [string]$Originals)
$ErrorActionPreference='Stop'
foreach($path in 'ReStoryVR-Setup.exe','runtime/ReStoryVR.dll','runtime/ReStoryButtons.exe'){
    $file=Split-Path $path -Leaf
    $expected=(Get-FileHash -LiteralPath (Join-Path $Originals $file) -Algorithm SHA256).Hash
    $built=(Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $path) -Algorithm SHA256).Hash
    if($expected -ne $built){throw "Binary mismatch for $file ($built vs $expected)"}
    "Matched $file $built"
}
