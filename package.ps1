$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try {
    & ./build.ps1
    $out=New-Item -ItemType Directory -Force -Path bin
    Compress-Archive -Path FluentIcons.exe,Guide.txt,Fluent-Redraw-Guide.md -DestinationPath "$out/FluentIcons-0.9.5-x64.zip" -Force
    if(Test-Path Icons){
        Compress-Archive -Path Icons -DestinationPath "$out/FluentIcons-Library.zip" -Force
    }
} finally { Pop-Location }
