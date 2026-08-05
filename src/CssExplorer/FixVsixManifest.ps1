param(
    [Parameter(Mandatory)]
    [string]$VsixPath,
    [Parameter(Mandatory)]
    [string]$ManifestPath
)

Add-Type -AssemblyName System.IO.Compression

$zip = [System.IO.Compression.ZipFile]::Open($VsixPath, [System.IO.Compression.ZipArchiveMode]::Update)
try {
    $entry = $zip.GetEntry("extension.vsixmanifest")
    $entry.Delete()

    $newEntry = $zip.CreateEntry("extension.vsixmanifest", [System.IO.Compression.CompressionLevel]::NoCompression)
    $stream = $newEntry.Open()
    try {
        $manifestBytes = [System.IO.File]::ReadAllBytes($ManifestPath)
        $stream.Write($manifestBytes, 0, $manifestBytes.Length)
    }
    finally {
        $stream.Dispose()
    }
}
finally {
    $zip.Dispose()
}

Write-Host "VSIX manifest replaced with source version."
