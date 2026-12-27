param([switch]$WithLab)
$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
New-Item -ItemType Directory -Force ..\dist | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = '..\dist\dgVoodoo.zip'
$url = 'https://github.com/dege-diosg/dgVoodoo2/releases/download/v2.87.8/dgVoodoo2_87_8.zip'
try {
    if (!(Test-Path $zip)) { Invoke-WebRequest -UseBasicParsing $url -OutFile $zip }
    if ((Get-FileHash $zip).Hash -ne '8F711A0CADD8D9B74A5092C2CC2805A07C5ACE9940D5ACD5E2EAF8007C979B9F') { throw 'dgVoodoo checksum mismatch' }
    $archive = [IO.Compression.ZipFile]::OpenRead((Resolve-Path $zip).Path)
    try {
        [IO.Compression.ZipFileExtensions]::ExtractToFile($archive.GetEntry('MS/x86/D3D9.dll'), (Join-Path $PSScriptRoot '..\dist\D3D9.dll'), $true)
    } finally { $archive.Dispose() }
} finally { if (Test-Path $zip) { Remove-Item -LiteralPath $zip } }
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /out:EmblemBuilder.exe /r:"$fx\WPF\PresentationCore.dll" /r:"$fx\WPF\WindowsBase.dll" /r:System.Xaml.dll Emblem.cs
if ($LASTEXITCODE) { throw "Icon build failed" }
try { & .\EmblemBuilder.exe
if ($LASTEXITCODE) { throw "Icon render failed" }
} finally { Remove-Item -LiteralPath .\EmblemBuilder.exe }
$common = @(
    '/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/codepage:65001',
    '/win32icon:Shell.ico', '/resource:Shell.ico,Shell.ico', '/resource:Main.xaml,Main.xaml',
    '/resource:Interface.tsv,Interface.tsv', '/resource:Gameplay.tsv,Gameplay.tsv',
    '/resource:Default.conf,dgVoodoo.conf', '/resource:..\dist\D3D9.dll,D3D9.dll',
    "/r:$fx\WPF\PresentationCore.dll", "/r:$fx\WPF\WindowsBase.dll",
    "/r:$fx\WPF\PresentationFramework.dll", '/r:System.Xaml.dll'
)
$sources = @(
    'Launcher.cs', 'Session.cs', 'Input.cs', 'Menu.cs', 'Slots.cs', 'Installer.cs', 'Diagnostics.cs', 'Text.cs'
)
& "$fx\csc.exe" @common /out:..\dist\TMNTLauncher.exe @sources
if ($LASTEXITCODE) { throw 'Launcher build failed' }
if ($WithLab) {
    & "$fx\csc.exe" @common /main:LabProgram /out:..\dist\TMNTLab.exe @sources ..\PracticeLab\Lab.cs ..\PracticeLab\StoryTools.cs
    if ($LASTEXITCODE) { throw 'Practice Lab build failed' }
}
} finally { Remove-Item -LiteralPath ..\dist\D3D9.dll,Shell.ico,Shell.png -ErrorAction SilentlyContinue; Pop-Location }
