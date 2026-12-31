<#
.SYNOPSIS
    Checks the integration's lifetime scopes on a running one-node Service Fabric cluster.
.DESCRIPTION
    Deploys the test/Test.Cluster.Application package, calls its actors, restarts the actor and
    stateful service replicas, and checks the lifetime events the application recorded. The
    application is removed afterward. Needs a local development cluster.
.PARAMETER ApplicationPackagePath
    The application package published from test/Test.Cluster.Application.
.PARAMETER ClusterEndpoint
    The cluster's HTTP management endpoint.
.PARAMETER WebEndpoint
    The test application's web endpoint.
.EXAMPLE
    ./build/Test-ServiceFabricCluster.ps1 -ApplicationPackagePath ./artifacts/ClusterTest
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)]
    [string]
    $ApplicationPackagePath,

    [Parameter()]
    [string]
    $ClusterEndpoint = 'http://localhost:19080',

    [Parameter()]
    [string]
    $WebEndpoint = 'http://localhost:8080'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$applicationName = 'ClusterTest'
$applicationType = 'ClusterTestType'

function Invoke-ClusterRequest {
    param(
        [Parameter(Mandatory)]
        [string]
        $Path,

        [Parameter()]
        [string]
        $Method = 'Get',

        [Parameter()]
        [hashtable]
        $Body
    )

    $separator = if ($Path.Contains('?')) { '&' } else { '?' }
    $request = @{
        Uri = "$ClusterEndpoint/$Path$($separator)api-version=6.0"
        Method = $Method
        ContentType = 'application/json'
    }
    if ($Body) {
        $request.Body = $Body | ConvertTo-Json -Compress
    }

    Invoke-RestMethod @request
}

function Wait-Condition {
    param(
        [Parameter(Mandatory)]
        [string]
        $Description,

        [Parameter(Mandatory)]
        [scriptblock]
        $Condition,

        [Parameter()]
        [int]
        $TimeoutSeconds = 120
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ($true) {
        try {
            $result = & $Condition
            if ($result) {
                return $result
            }
        }
        catch {
            Write-Verbose -Message "$($Description): $($_.Exception.Message)"
        }

        if ((Get-Date) -gt $deadline) {
            throw "Timed out waiting for $Description."
        }

        Start-Sleep -Seconds 2
    }
}

function Assert-Condition {
    param(
        [Parameter(Mandatory)]
        [bool]
        $Condition,

        [Parameter(Mandatory)]
        [string]
        $Message
    )

    if (-not $Condition) {
        throw "Assertion failed: $Message"
    }

    Write-Output "Passed: $Message"
}

function Get-ProbeEvent {
    # Invoke-RestMethod writes a JSON array as one object; emitting the variable unrolls it.
    $events = Invoke-RestMethod -Uri "$WebEndpoint/events"
    $events
}

function Restart-ServiceReplica {
    [CmdletBinding(SupportsShouldProcess)]
    param(
        [Parameter(Mandatory)]
        [string]
        $ServiceName
    )

    $partition = (Invoke-ClusterRequest -Path "Services/$applicationName~$ServiceName/`$/GetPartitions").Items[0]
    $partitionId = $partition.PartitionInformation.Id
    $replica = (Invoke-ClusterRequest -Path "Partitions/$partitionId/`$/GetReplicas").Items[0]
    if ($PSCmdlet.ShouldProcess("$ServiceName replica $($replica.ReplicaId)", 'Restart')) {
        Invoke-ClusterRequest -Method Post -Path "Nodes/$($replica.NodeName)/`$/GetPartitions/$partitionId/`$/GetReplicas/$($replica.ReplicaId)/`$/Restart" | Out-Null
    }
}

function Remove-TestApplication {
    [CmdletBinding(SupportsShouldProcess)]
    param()

    if (-not $PSCmdlet.ShouldProcess("fabric:/$applicationName", 'Remove')) {
        return
    }

    # Either may not exist yet, so failures are expected.
    try {
        Invoke-ClusterRequest -Method Post -Path "Applications/$applicationName/`$/Delete?ForceRemove=true" | Out-Null
    }
    catch {
        Write-Verbose -Message "Delete: $($_.Exception.Message)"
    }

    try {
        Invoke-ClusterRequest -Method Post -Path "ApplicationTypes/$applicationType/`$/Unprovision" -Body @{ ApplicationTypeVersion = '1.0.0' } | Out-Null
    }
    catch {
        Write-Verbose -Message "Unprovision: $($_.Exception.Message)"
    }
}

if (-not $PSCmdlet.ShouldProcess($ClusterEndpoint, "Deploy and test fabric:/$applicationName")) {
    return
}

# A one-node development cluster normally reports Warning.
Wait-Condition -Description 'a healthy cluster' -TimeoutSeconds 600 -Condition {
    (Invoke-ClusterRequest -Path '$/GetClusterHealth').AggregatedHealthState -in 'Ok', 'Warning'
} | Out-Null

# A development cluster keeps its image store on a file share, so uploading is a copy.
[xml]$manifest = (Invoke-ClusterRequest -Path '$/GetClusterManifest').Manifest
$imageStore = $manifest.ClusterManifest.FabricSettings.Section |
    Where-Object -Property Name -EQ -Value Management |
    ForEach-Object -Process { $_.Parameter } |
    Where-Object -Property Name -EQ -Value ImageStoreConnectionString |
    Select-Object -ExpandProperty Value
if (-not $imageStore.StartsWith('file:')) {
    throw "Only a file image store is supported, not $imageStore."
}

Remove-TestApplication
$imageStorePath = Join-Path -Path $imageStore.Substring('file:'.Length) -ChildPath $applicationName
Remove-Item -LiteralPath $imageStorePath -Recurse -Force -ErrorAction SilentlyContinue
Copy-Item -LiteralPath $ApplicationPackagePath -Destination $imageStorePath -Recurse

try {
    Invoke-ClusterRequest -Method Post -Path 'ApplicationTypes/$/Provision' -Body @{ ApplicationTypeBuildPath = $applicationName } | Out-Null
    Invoke-ClusterRequest -Method Post -Path 'Applications/$/Create' -Body @{
        Name = "fabric:/$applicationName"
        TypeName = $applicationType
        TypeVersion = '1.0.0'
    } | Out-Null

    # Actors on one replica share its context; each actor has its own actor dependency.
    $first = Wait-Condition -Description 'the first actor' -Condition { Invoke-RestMethod -Uri "$WebEndpoint/actors/1" }
    $firstAgain = Invoke-RestMethod -Uri "$WebEndpoint/actors/1"
    $second = Invoke-RestMethod -Uri "$WebEndpoint/actors/2"
    Assert-Condition -Condition ($first.contextId -eq $second.contextId) -Message 'Actors on one replica share InstancePerServiceContext components.'
    Assert-Condition -Condition ($first.actorServiceContextId -eq $first.contextId) -Message 'The custom actor service resolves from the replica scope.'
    Assert-Condition -Condition ($first.actorDependencyId -eq $firstAgain.actorDependencyId) -Message 'An actor keeps its InstancePerActor components between calls.'
    Assert-Condition -Condition ($first.actorDependencyId -ne $second.actorDependencyId) -Message 'Each actor gets its own InstancePerActor components.'

    # Service Fabric deactivates the actors after the replica closes, so the replica's
    # components have to outlive the close.
    Restart-ServiceReplica -ServiceName ProbeActorService
    $events = Wait-Condition -Description 'the actor replica scope to be disposed' -Condition {
        $current = Get-ProbeEvent
        if ($current | Where-Object -FilterScript { $_.kind -eq 'context-disposed' -and $_.id -eq $first.contextId }) {
            $current
        }
    }
    $replicaEvents = @($events | Where-Object -FilterScript { $_.contextId -eq $first.contextId -or $_.id -eq $first.contextId })
    $replicaEvents | Format-Table -AutoSize | Out-String | Write-Output
    $deactivated = @($replicaEvents | Where-Object -Property kind -EQ -Value 'actor-deactivated')
    $disposed = @($replicaEvents | Where-Object -Property kind -EQ -Value 'actor-disposed')
    Assert-Condition -Condition ($deactivated.Count -eq 2) -Message 'Both actors deactivate after the replica closes.'
    Assert-Condition -Condition (-not ($deactivated | Where-Object -Property contextDisposed)) -Message 'Deactivating actors can still use the replica components.'
    Assert-Condition -Condition ($disposed.Count -eq 2 -and -not ($disposed | Where-Object -Property contextDisposed)) -Message 'Actor components are disposed before the replica components.'
    Assert-Condition -Condition ($replicaEvents[-1].kind -eq 'context-disposed') -Message 'The replica components are disposed last.'

    $restarted = Wait-Condition -Description 'the restarted actor replica' -Condition {
        $report = Invoke-RestMethod -Uri "$WebEndpoint/actors/1"
        if ($report.contextId -ne $first.contextId) {
            $report
        }
    }
    Assert-Condition -Condition ($restarted.contextId -ne $first.contextId) -Message 'A restarted replica gets a new replica scope.'

    # Stateful service scopes are disposed when the replica closes.
    $statefulContext = Wait-Condition -Description 'the stateful service' -Condition {
        @(Get-ProbeEvent | Where-Object -FilterScript { $_.kind -eq 'context-created' -and $_.service -like '*/ProbeStatefulService' })[-1]
    }
    Restart-ServiceReplica -ServiceName ProbeStatefulService
    $events = Wait-Condition -Description 'the stateful service to restart' -Condition {
        $current = Get-ProbeEvent
        $created = @($current | Where-Object -FilterScript { $_.kind -eq 'context-created' -and $_.service -like '*/ProbeStatefulService' })
        if ($created[-1].id -ne $statefulContext.id) {
            $current
        }
    }
    Assert-Condition -Condition ([bool]($events | Where-Object -FilterScript { $_.kind -eq 'context-disposed' -and $_.id -eq $statefulContext.id })) -Message 'A closed stateful service replica disposes its scope.'
}
catch {
    try {
        Write-Output 'Recorded events:'
        Get-ProbeEvent | Format-Table -AutoSize | Out-String | Write-Output
    }
    catch {
        Write-Warning -Message "Couldn't read the recorded events: $($_.Exception.Message)"
    }

    throw
}
finally {
    Remove-TestApplication
}
