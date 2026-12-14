#Requires -Version 5.1
param(
    [Parameter(Mandatory = $true)]
    [string]$PublishDirectory
)

$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $PublishDirectory).ProviderPath
foreach ($file in 'Cortex.exe', 'Cortex.dll', 'hostpolicy.dll', 'PresentationFramework.dll') {
    if (-not (Test-Path -LiteralPath (Join-Path $source $file) -PathType Leaf)) {
        throw "Usa la carpeta de una publicacion Release autocontenida. Falta $file."
    }
}

$programs = [IO.Path]::GetFullPath((Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs'))
$install = Join-Path $programs 'Cortex'
$executable = Join-Path $install 'Cortex.exe'
$startMenu = [Environment]::GetFolderPath('Programs')
$shortcutPath = Join-Path $startMenu 'Cortex.lnk'

if (Get-Process -Name Cortex -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $executable }) {
    throw 'Cierra la copia instalada de Cortex desde su bandeja y vuelve a ejecutar el instalador.'
}

$null = New-Item -ItemType Directory -Path $programs, $startMenu -Force
$suffix = [Guid]::NewGuid().ToString('N')
$staging = Join-Path $programs "Cortex-staging-$suffix"
$backup = Join-Path $programs "Cortex-backup-$suffix"
$replaced = $false
$installed = $false
$saved = $false
try {
    $null = New-Item -ItemType Directory -Path $staging
    Get-ChildItem -LiteralPath $source -Force | Copy-Item -Destination $staging -Recurse -Force
    if (Test-Path -LiteralPath $install) {
        Move-Item -LiteralPath $install -Destination $backup
        $replaced = $true
    }
    Move-Item -LiteralPath $staging -Destination $install
    $installed = $true

    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $executable
    $shortcut.WorkingDirectory = $install
    $shortcut.IconLocation = "$executable,0"
    $shortcut.Description = 'Cortex'
    $shortcut.Save()
    $saved = $true
}
catch {
    if ($installed) {
        Move-Item -LiteralPath $install -Destination $staging
    }
    if ($replaced) {
        Move-Item -LiteralPath $backup -Destination $install
    }
    throw
}
finally {
    $obsolete = @($staging)
    if ($saved -and $replaced) {
        $obsolete += $backup
    }
    foreach ($path in $obsolete) {
        if (Test-Path -LiteralPath $path) {
            $resolved = (Resolve-Path -LiteralPath $path).ProviderPath
            if ([IO.Path]::GetDirectoryName($resolved) -eq $programs) {
                Remove-Item -LiteralPath $resolved -Recurse -Force
            }
        }
    }
}

Write-Output $shortcutPath
