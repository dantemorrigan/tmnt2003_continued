$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot '..\src\build.ps1') -WithLab
