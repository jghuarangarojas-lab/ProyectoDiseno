#!/usr/bin/env pwsh
[CmdletBinding()]
param(
    [switch] $SkipRestore,
    [switch] $SkipTests
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$backend = Join-Path $root 'backend'

# Soluciones por microservicio (matriz de CI).
$services = @(
    @{ Name = 'ms-auth';           Solution = 'ms-auth.sln' },
    @{ Name = 'ms-inventory';      Solution = 'MsInventory.sln' },
    @{ Name = 'ms-iot-monitoring'; Solution = 'Iot.sln' },
    @{ Name = 'ms-irrigation';     Solution = 'Irrigation.sln' },
    @{ Name = 'ms-commercial';     Solution = 'MsCommercial.sln' },
    @{ Name = 'ms-delivery';       Solution = 'MsDelivery.sln' },
    @{ Name = 'ms-services';       Solution = 'MsServices.sln' }
)

$failures = [System.Collections.Generic.List[string]]::new()

function Invoke-Step {
    param(
        [string] $Description,
        [string[]] $Arguments
    )

    Write-Host "=== $Description ===" -ForegroundColor Cyan
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        $script:failures.Add("$Description (exit $LASTEXITCODE)")
        Write-Host "[FAIL] $Description" -ForegroundColor Red
        return $false
    }
    return $true
}

foreach ($service in $services) {
    $solution = Join-Path (Join-Path $backend $service.Name) $service.Solution
    if (-not (Test-Path $solution)) {
        $failures.Add("Solución no encontrada: $solution")
        Write-Host "[WARN] Solución no encontrada: $solution" -ForegroundColor Yellow
        continue
    }

    if (-not $SkipRestore) {
        if (-not (Invoke-Step -Description "Restore $($service.Name)" -Arguments @('restore', $solution))) { continue }
    }
    if (-not (Invoke-Step -Description "Build $($service.Name)" -Arguments @('build', $solution, '-c', 'Release', '--no-restore'))) { continue }
}

# El gateway no tiene .sln propia.
$gateway = Join-Path $backend 'api-gateway\ApiGateway.csproj'
if (Test-Path $gateway) {
    if (-not $SkipRestore) {
        Invoke-Step -Description 'Restore api-gateway' -Arguments @('restore', $gateway) | Out-Null
    }
    Invoke-Step -Description 'Build api-gateway' -Arguments @('build', $gateway, '-c', 'Release', '--no-restore') | Out-Null
}

if (-not $SkipTests) {
    # Descubrir los proyectos de test directamente: algunas .sln no los incluyen.
    $testProjects = Get-ChildItem -Path $backend -Recurse -Filter '*Tests.csproj' -ErrorAction Stop |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
        Sort-Object FullName

    if ($testProjects.Count -eq 0) {
        $failures.Add('No se encontraron proyectos de test.')
    }

    foreach ($project in $testProjects) {
        $name = $project.Directory.Name

        # Cuatro proyectos de test no están incluidos en su .sln: hay que
        # restaurarlos explícitamente o --no-restore falla en un checkout limpio.
        if (-not $SkipRestore) {
            if (-not (Invoke-Step -Description "Restore tests $name" -Arguments @('restore', $project.FullName))) { continue }
        }

        if (-not (Invoke-Step -Description "Test $name" -Arguments @('test', $project.FullName, '-c', 'Release', '--no-restore', '--nologo'))) { continue }
    }
}

if ($failures.Count -gt 0) {
    Write-Host "`nResumen de fallos:" -ForegroundColor Red
    $failures | ForEach-Object { Write-Host " - $_" -ForegroundColor Red }
    exit 1
}

Write-Host 'All done.' -ForegroundColor Green
