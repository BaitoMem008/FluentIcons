$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try {
$net="C:/Windows/Microsoft.NET/Framework64/v4.0.30319"
$refs=@("/r:$net/WPF/PresentationFramework.dll","/r:$net/WPF/PresentationCore.dll","/r:$net/WPF/WindowsBase.dll","/r:System.Xaml.dll")
& "$net/csc.exe" /nologo /platform:x64 /win32icon:App.ico  /target:winexe /out:FluentIcons.exe @refs DesignPrompts.cs /resource:Design\Common.md,Design.Common /resource:Design\Software.md,Design.Software /resource:Design\Game.md,Design.Game Studio.cs Engine.cs Design.cs Sync.cs Public.cs Store.cs Special.cs AI.cs  /r:System.Net.Http.dll /r:System.Web.Extensions.dll Render.cs GameSR.cs ApiSettings.cs /r:System.Security.dll /resource:GameArt.png,GameArt /resource:assets\155.png,Sample0 /resource:assets\168.png,Sample1 /resource:assets\173.png,Sample2  /r:System.Drawing.dll
if ($LASTEXITCODE -ne 0) {throw "Compilation failed"}
} finally {Pop-Location}
