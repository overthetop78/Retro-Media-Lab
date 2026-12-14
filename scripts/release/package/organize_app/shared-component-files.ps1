function Get-RetroMediaLabFileHashes {
    param([object[]]$Files)

    $hashes = @{}
    foreach ($file in $Files) {
        if (-not $hashes.ContainsKey($file.Name)) {
            $hashes[$file.Name] = [Collections.Generic.HashSet[string]]::new(
                [StringComparer]::OrdinalIgnoreCase)
        }
        $null = $hashes[$file.Name].Add((Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash)
        if ($file.Extension -ieq '.dll') {
            try {
                $identity = [Reflection.AssemblyName]::GetAssemblyName($file.FullName).FullName
                $null = $hashes[$file.Name].Add("assembly:$identity")
            }
            catch [BadImageFormatException] {
                # Native libraries are compared by their content only.
            }
        }
    }
    return $hashes
}

function Copy-RetroMediaLabComponentFiles {
    param(
        [string]$SourceDirectory,
        [string]$DestinationDirectory,
        [hashtable]$SharedHashes,
        [string[]]$RequiredFiles,
        [string]$AssetsDestinationDirectory
    )

    foreach ($source in Get-ChildItem -LiteralPath $SourceDirectory -Recurse -File) {
        $relativePath = $source.FullName.Substring($SourceDirectory.Length).TrimStart('\', '/')
        $isExternalAsset = $relativePath -match '^Assets[\\/]'
        if (-not $isExternalAsset -and $source.Name -notin $RequiredFiles -and $SharedHashes.ContainsKey($source.Name)) {
            $sourceHash = (Get-FileHash -LiteralPath $source.FullName -Algorithm SHA256).Hash
            if ($SharedHashes[$source.Name].Contains($sourceHash)) { continue }
            if ($source.Extension -ieq '.dll') {
                try {
                    $identity = [Reflection.AssemblyName]::GetAssemblyName($source.FullName).FullName
                    if ($SharedHashes[$source.Name].Contains("assembly:$identity")) { continue }
                }
                catch [BadImageFormatException] {
                    # Preserve different native libraries.
                }
            }
        }
        $destinationRoot = if ($isExternalAsset -and -not [string]::IsNullOrWhiteSpace($AssetsDestinationDirectory)) { $AssetsDestinationDirectory } else { $DestinationDirectory }
        $target = Join-Path $destinationRoot $relativePath
        $targetDirectory = Split-Path -Parent $target
        if (-not (Test-Path -LiteralPath $targetDirectory -PathType Container)) {
            New-Item -ItemType Directory -Path $targetDirectory -Force | Out-Null
        }
        Copy-Item -LiteralPath $source.FullName -Destination $target -Force
    }
}

function Assert-RetroMediaLabSharedLibraries {
    param([Parameter(Mandatory = $true)][string]$ApplicationDirectory)

    $chipsName = 'retromedialab.chips.dll'
    $expected = [IO.Path]::GetFullPath((Join-Path $ApplicationDirectory "lib\$chipsName"))
    if (-not (Test-Path -LiteralPath $expected -PathType Leaf)) {
        throw "Shared Chips library is missing: $expected"
    }
    $copies = @(Get-ChildItem -LiteralPath $ApplicationDirectory -Recurse -File -Filter $chipsName)
    if ($copies.Count -ne 1 -or $copies[0].FullName -ine $expected) {
        throw 'Chips must be supplied once by the application, in lib, not copied into modules.'
    }
}
