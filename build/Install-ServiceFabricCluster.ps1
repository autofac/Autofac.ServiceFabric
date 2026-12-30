<#
.SYNOPSIS
    Installs Service Fabric and starts a one-node development cluster.
.DESCRIPTION
    Downloads the Service Fabric runtime and SDK, checks their hashes, installs them, and creates a
    one-node development cluster. Meant for disposable Windows CI runners; on a workstation, install
    the SDK and start the development cluster yourself.
.PARAMETER DownloadPath
    Folder the installers are downloaded to.
.EXAMPLE
    ./build/Install-ServiceFabricCluster.ps1 -DownloadPath $env:RUNNER_TEMP
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter()]
    [string]
    $DownloadPath = [System.IO.Path]::GetTempPath()
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

# The runner image ships an older Service Fabric than the test packages pair with.
$downloadBase = 'https://download.microsoft.com/download/b/8/a/b8a2fb98-0ec1-41e5-be98-9d8b5abf7856'
$installers = @(
    @{ File = 'MicrosoftServiceFabric.11.8.121.1.exe'; Hash = '0934E411EA53FD6D1F7F244AF72A8CB7A2E9C7360793C1E535576DE5347C5F5C' },
    @{ File = 'MicrosoftServiceFabricSDK.8.8.121.msi'; Hash = 'BD4570D6EE25AB99D111C5E83118CF1241A1360D410B3172E9470F05F8A0F598' }
)

if (-not $PSCmdlet.ShouldProcess('this machine', 'Install Service Fabric and create a one-node cluster')) {
    return
}

foreach ($installer in $installers) {
    $installer.Path = Join-Path -Path $DownloadPath -ChildPath $installer.File
    Invoke-WebRequest -Uri "$downloadBase/$($installer.File)" -OutFile $installer.Path
    if ((Get-FileHash -LiteralPath $installer.Path -Algorithm SHA256).Hash -ne $installer.Hash) {
        throw "Checksum mismatch for $($installer.File)."
    }
}

# The installer and the cluster setup script run Windows PowerShell, which can't load its own
# modules from the module path PowerShell 7 hands down.
$modulePath = $env:PSModulePath
$env:PSModulePath = @(
    (Join-Path -Path $env:ProgramFiles -ChildPath 'WindowsPowerShell\Modules'),
    (Join-Path -Path $env:SystemRoot -ChildPath 'System32\WindowsPowerShell\v1.0\Modules')
) -join [System.IO.Path]::PathSeparator
try {
    & $installers[0].Path /accepteula /quiet /force
    if ($LASTEXITCODE -ne 0) {
        Get-ChildItem -Path $env:TEMP -Filter '*Fabric*.log' -Recurse -ErrorAction SilentlyContinue |
            ForEach-Object -Process { Write-Output "==== $($_.FullName)"; Get-Content -LiteralPath $_.FullName -Tail 60 }
        throw "Runtime install failed with exit code $LASTEXITCODE."
    }

    $sdk = Start-Process -FilePath msiexec.exe -ArgumentList '/i', $installers[1].Path, '/qn', '/norestart' -Wait -PassThru
    if ($sdk.ExitCode -ne 0) {
        throw "SDK install failed with exit code $($sdk.ExitCode)."
    }

    # The runner's MySQL bin folder is on the PATH, and its libprotobuf.dll loads in place of
    # Service Fabric's, so the host dies before it starts.
    Get-Command -Name libprotobuf.dll -All -ErrorAction SilentlyContinue |
        Select-Object -ExpandProperty Source -Unique |
        Where-Object -FilterScript { $_ -match '\\MySQL\\[^\\]+\\bin\\libprotobuf\.dll$' } |
        ForEach-Object -Process { Remove-Item -LiteralPath (Split-Path -Path $_ -Parent) -Recurse -Force }

    $setup = Join-Path -Path $env:ProgramFiles -ChildPath 'Microsoft SDKs\Service Fabric\ClusterSetup\DevClusterSetup.ps1'
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $setup -CreateOneNodeCluster
}
finally {
    $env:PSModulePath = $modulePath
}

# The setup script reports success whether or not the host starts.
if ((Get-Service -Name FabricHostSvc).Status -ne 'Running') {
    Get-WinEvent -LogName 'Microsoft-ServiceFabric/Admin' -MaxEvents 30 -ErrorAction SilentlyContinue |
        Format-List -Property TimeCreated, LevelDisplayName, Message
    throw 'FabricHostSvc did not start.'
}
