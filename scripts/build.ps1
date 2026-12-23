param([switch]$Test, [switch]$Screenshots)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    $fx = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $fx 'csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) { throw 'Install .NET Framework 4.8 on Windows x64.' }
    New-Item -ItemType Directory -Path 'out' -Force | Out-Null
    $flags = @(
        '/nologo', '/codepage:65001', '/platform:x64', '/optimize+', '/warnaserror+',
        '/win32icon:assets/Aster.ico', '/resource:assets/Aster.ico,Aster.ico',
        '/resource:src/Main.xaml,Main.xaml', "/lib:$fx\WPF",
        '/reference:System.IO.Compression.dll,Microsoft.CSharp.dll',
        '/reference:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll'
    )
    foreach ($file in Get-ChildItem -LiteralPath src/i18n -Filter '*.txt') {
        $flags += "/resource:src/i18n/$($file.Name),Aster.$($file.Name)"
    }
    & $compiler @flags /target:winexe /out:out/Aster.exe 'src\*.cs'
    if ($LASTEXITCODE) { throw 'Aster build failed.' }
    if ($Test -or $Screenshots) {
        & $compiler @flags /target:exe /main:Tests /out:out/Tests.exe 'src\*.cs' 'tests\*.cs'
        if ($LASTEXITCODE) { throw 'Test build failed.' }
        $options = @()
        if ($Screenshots) { $options += (Resolve-Path -LiteralPath 'docs/images').Path }
        & .\out\Tests.exe @options
        if ($LASTEXITCODE) { throw 'Tests failed.' }
    }
} finally {
    Pop-Location
}
