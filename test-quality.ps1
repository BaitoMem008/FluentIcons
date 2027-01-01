$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try {
    Add-Type -AssemblyName PresentationCore,System.Drawing
    $app=[Reflection.Assembly]::LoadFile((Resolve-Path FluentIcons.exe).Path)
    $qc=$app.GetType("IconQuality")
    $src=$qc.GetMethod("Source")
    function Test-Frame([int]$n,[bool]$empty,[bool]$expectPass) {
        $buf=New-Object byte[] ($n*$n*4)
        if(!$empty){for($i=16;$i -lt $n-16;$i++){for($j=16;$j -lt $n-16;$j++){$buf[4*($i*$n+$j)+3]=255}}}
        $bmp=[Windows.Media.Imaging.BitmapSource]::Create($n,$n,96,96,[Windows.Media.PixelFormats]::Bgra32,$null,$buf,4*$n)
        $passed=$true
        try { $null=$src.Invoke($null,@($bmp,$false)) } catch {if($_.Exception.GetBaseException() -isnot [IO.InvalidDataException]){throw};$passed=$false}
        if($passed -ne $expectPass){throw "Unexpected quality check result"}
    }
    Test-Frame 256 $true $false
    Test-Frame 48 $false $false
    Test-Frame 256 $false $true
    $method=$app.GetType('DesignPrompts').GetMethod('Software')
    if(!$method.Invoke($null,@('test')).Contains('88%')){throw "Missing design prompt"}
    if($app.GetManifestResourceNames() -contains 'GameArt'){throw "Embedded library"}
    Write-Output "Quality tests passed"
}finally{Pop-Location}
