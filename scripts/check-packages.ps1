<#
    Checks the two library packages against what the applications that install them rely on:
    the files under lib\, what each package says about itself, what it depends on for each
    target framework, that the .NET Framework build inside is the very file the web site runs,
    and that the .NET 10 build next to it is the same assembly built for .NET 10.

    Usage, after the solution is built and the packages are in artifacts\:
        ./scripts/check-packages.ps1
#>
param(
    [string]$Packages = (Join-Path $PSScriptRoot "..\artifacts"),
    [string]$SiteBin = (Join-Path $PSScriptRoot "..\src\Acme.OrderDesk.Web\bin")
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression.FileSystem

# The names a .nuspec gives the two target frameworks.
$net48 = ".NETFramework4.8"
$net10 = "net10.0"

$expected = @(
    @{
        Id           = "Acme.Common"
        Version      = "1.4.2"
        Description  = "Shared helpers for Acme line-of-business applications: configuration, logging, mail, money and text."
        ReleaseNotes = "1.4.2: Mailer writes to a pickup directory when one is configured."
        Lib          = @("lib/net48/Acme.Common.dll", "lib/net48/Acme.Common.pdb", "lib/net10.0/Acme.Common.dll", "lib/net10.0/Acme.Common.pdb")
        # An application on .NET Framework is asked for nothing it was not asked for before.
        Needs        = @{ $net48 = @(); $net10 = @("System.Configuration.ConfigurationManager 10.0.16") }
        Framework    = @{ $net48 = @("System.Configuration", "System.Web"); $net10 = @() }
    },
    @{
        Id           = "Acme.Data"
        Version      = "2.1.0"
        Description  = "One-line ADO.NET data access for Acme line-of-business applications, plus CSV export and first-run database setup."
        ReleaseNotes = "2.1.0: Insert returns the new row id."
        Lib          = @("lib/net48/Acme.Data.dll", "lib/net48/Acme.Data.pdb", "lib/net10.0/Acme.Data.dll", "lib/net10.0/Acme.Data.pdb")
        Needs        = @{ $net48 = @("Acme.Common 1.4.2"); $net10 = @("Acme.Common 1.4.2", "System.Configuration.ConfigurationManager 10.0.16") }
        Framework    = @{ $net48 = @("System.Configuration", "System.Data"); $net10 = @() }
    }
)

function Assert-Same([string]$expectedText, [string]$actualText, [string]$what) {
    if ($expectedText -cne $actualText) {
        throw "FAILED: $what.`n  expected: $expectedText`n  actual:   $actualText"
    }
    Write-Host "  ok  $what"
}

function Join-Sorted($items) {
    return (@($items) | Sort-Object) -join "; "
}

function Get-Hash([byte[]]$bytes) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return [System.BitConverter]::ToString($sha.ComputeHash($bytes)) } finally { $sha.Dispose() }
}

function Read-Entry($entry) {
    $stream = $entry.Open()
    try {
        $memory = New-Object System.IO.MemoryStream
        $stream.CopyTo($memory)
        return , $memory.ToArray()
    }
    finally { $stream.Dispose() }
}

# The packages a .nuspec lists for one target framework. An old-style .nuspec lists them once, for every framework.
function Get-Needs($metadata, [string]$framework) {
    $dependencies = $metadata.SelectSingleNode("*[local-name()='dependencies']")
    if ($null -eq $dependencies) { return @() }
    $groups = @($dependencies.SelectNodes("*[local-name()='group']"))
    if ($groups.Count -eq 0) {
        $nodes = @($dependencies.SelectNodes("*[local-name()='dependency']"))
    }
    else {
        $group = $groups | Where-Object { $_.GetAttribute("targetFramework") -eq $framework }
        if ($null -eq $group) { throw "FAILED: the package lists no dependencies for $framework" }
        $nodes = @($group.SelectNodes("*[local-name()='dependency']"))
    }
    return @($nodes | ForEach-Object { $_.GetAttribute("id") + " " + $_.GetAttribute("version") })
}

# The framework assemblies a .nuspec asks for on one target framework.
function Get-FrameworkAssemblies($metadata, [string]$framework) {
    $nodes = @($metadata.SelectNodes("*[local-name()='frameworkAssemblies']/*[local-name()='frameworkAssembly']"))
    return @($nodes |
        Where-Object { $_.GetAttribute("targetFramework") -in @("", $framework) } |
        ForEach-Object { $_.GetAttribute("assemblyName") })
}

# The target framework an assembly was built for, as the compiler wrote it into the assembly.
function Get-TargetFramework([byte[]]$bytes) {
    $text = [System.Text.Encoding]::ASCII.GetString($bytes)
    $found = [regex]::Matches($text, '\.NET[A-Za-z]+,Version=v[0-9.]+') | ForEach-Object { $_.Value } | Sort-Object -Unique
    return @($found) -join "; "
}

# Name and version of an assembly, read from a copy of it on disk.
function Get-Identity([byte[]]$bytes) {
    $copy = [System.IO.Path]::GetTempFileName()
    try {
        [System.IO.File]::WriteAllBytes($copy, $bytes)
        $name = [System.Reflection.AssemblyName]::GetAssemblyName($copy)
        return $name.Name + " " + $name.Version
    }
    finally { Remove-Item $copy -ErrorAction SilentlyContinue }
}

function Get-Text($metadata, [string]$name) {
    $node = $metadata.SelectSingleNode("*[local-name()='$name']")
    if ($null -eq $node) { return "(none)" }
    return $node.InnerText
}

foreach ($package in $expected) {
    $id = $package.Id
    $file = Join-Path $Packages "$id.$($package.Version).nupkg"
    Write-Host "$id $($package.Version)"
    if (-not (Test-Path $file)) { throw "FAILED: $file was not built" }

    $zip = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path $file).Path)
    try {
        $names = @($zip.Entries | ForEach-Object { $_.FullName })

        # 1. What the package installs
        $plumbing = '^(\[Content_Types\]\.xml|_rels/.*|package/.*|[^/]+\.nuspec)$'
        $payload = @($names | Where-Object { $_ -notmatch $plumbing })
        Assert-Same (Join-Sorted $package.Lib) (Join-Sorted $payload) "it installs these files and no others"

        # 2. What the package says about itself
        $nuspecEntry = $zip.Entries | Where-Object { $_.FullName -eq "$id.nuspec" }
        if ($null -eq $nuspecEntry) { throw "FAILED: $id.nuspec is not in the package" }
        $nuspec = New-Object System.Xml.XmlDocument
        $nuspec.LoadXml([System.Text.Encoding]::UTF8.GetString((Read-Entry $nuspecEntry)).TrimStart([char]0xFEFF))
        $metadata = $nuspec.DocumentElement.SelectSingleNode("*[local-name()='metadata']")

        Assert-Same $id (Get-Text $metadata "id") "id"
        Assert-Same $package.Version (Get-Text $metadata "version") "version"
        Assert-Same "Acme Supply Co." (Get-Text $metadata "authors") "authors"
        Assert-Same $package.Description (Get-Text $metadata "description") "description"
        Assert-Same $package.ReleaseNotes (Get-Text $metadata "releaseNotes") "release notes"
        Assert-Same "Copyright (c) Acme Supply Co. 2012" (Get-Text $metadata "copyright") "copyright"
        Assert-Same "acme internal" (Get-Text $metadata "tags") "tags"
        # A package that leaves requireLicenseAcceptance out does not ask either.
        $asks = Get-Text $metadata "requireLicenseAcceptance"
        if ($asks -eq "(none)") { $asks = "false" }
        Assert-Same "false" $asks "no license prompt"

        # 3. What it brings along, per target framework
        foreach ($framework in ($package.Needs.Keys | Sort-Object)) {
            Assert-Same (Join-Sorted $package.Needs[$framework]) (Join-Sorted (Get-Needs $metadata $framework)) "packages it needs on $framework"
        }
        foreach ($framework in ($package.Framework.Keys | Sort-Object)) {
            Assert-Same (Join-Sorted $package.Framework[$framework]) (Join-Sorted (Get-FrameworkAssemblies $metadata $framework)) "framework assemblies it asks for on $framework"
        }

        # 4. The .NET Framework build in the package is the file the site runs
        $packed = $zip.Entries | Where-Object { $_.FullName -eq "lib/net48/$id.dll" }
        $inSite = Join-Path $SiteBin "$id.dll"
        if (-not (Test-Path $inSite)) { throw "FAILED: $inSite does not exist; build the solution first" }
        Assert-Same (Get-Hash ([System.IO.File]::ReadAllBytes((Resolve-Path $inSite).Path))) (Get-Hash (Read-Entry $packed)) "lib/net48/$id.dll is byte for byte the file in the site's bin folder"

        # 5. The .NET 10 build next to it is the same assembly, built for .NET 10
        $forNet48 = Read-Entry $packed
        $forNet10 = Read-Entry ($zip.Entries | Where-Object { $_.FullName -eq "lib/net10.0/$id.dll" })
        Assert-Same ".NETFramework,Version=v4.8" (Get-TargetFramework $forNet48) "lib/net48/$id.dll was built for .NET Framework 4.8"
        Assert-Same ".NETCoreApp,Version=v10.0" (Get-TargetFramework $forNet10) "lib/net10.0/$id.dll was built for .NET 10"
        Assert-Same (Get-Identity $forNet48) (Get-Identity $forNet10) "both builds carry the same assembly name and version"
    }
    finally { $zip.Dispose() }
}

Write-Host "Package checks passed."
