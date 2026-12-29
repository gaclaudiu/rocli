# Installs the latest rocli release for the current user. No administrator rights needed.
& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'   # makes downloads much faster in Windows PowerShell
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

    $base = 'https://github.com/gaclaudiu/rocli/releases/latest/download'
    $dir = Join-Path $env:LOCALAPPDATA 'Programs\rocli'
    $arch = if ($env:PROCESSOR_ARCHITEW6432) { $env:PROCESSOR_ARCHITEW6432 } else { $env:PROCESSOR_ARCHITECTURE }
    $rid = switch ($arch) { 'AMD64' { 'win-x64' } 'ARM64' { 'win-arm64' } default { throw "Unsupported processor: $arch" } }

    $tmp = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tmp | Out-Null
    try {
        Invoke-WebRequest "$base/SHA256SUMS.txt" -OutFile "$tmp\SHA256SUMS.txt" -UseBasicParsing
        $line = Get-Content "$tmp\SHA256SUMS.txt" | Where-Object { $_ -match "  rocli-[0-9.]+-$rid\.zip$" }
        if (-not $line) { throw "No build for $rid." }
        $hash, $file = $line -split '\s+'

        Write-Host "Downloading $file..."
        Invoke-WebRequest "$base/$file" -OutFile "$tmp\$file" -UseBasicParsing
        if ((Get-FileHash "$tmp\$file" -Algorithm SHA256).Hash -ne $hash) { throw 'Checksum mismatch, nothing installed.' }

        Expand-Archive "$tmp\$file" -DestinationPath "$tmp\unpacked"
        New-Item -ItemType Directory -Force -Path $dir | Out-Null
        Copy-Item "$tmp\unpacked\rocli.exe" $dir -Force
    }
    finally {
        Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
    }

    # Read PATH without expanding %VARIABLES%, so existing entries are kept as written.
    $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Environment', $true)
    $path = [string]$key.GetValue('Path', '', 'DoNotExpandEnvironmentNames')
    if (($path -split ';') -notcontains $dir) {
        $key.SetValue('Path', (($path.TrimEnd(';'), $dir) -ne '' -join ';'), 'ExpandString')
        # Setting any variable this way tells Windows that the environment changed.
        [Environment]::SetEnvironmentVariable('ROCLI_PATH_REFRESH', '1', 'User')
        [Environment]::SetEnvironmentVariable('ROCLI_PATH_REFRESH', $null, 'User')
    }
    $key.Close()
    if (($env:Path -split ';') -notcontains $dir) { $env:Path = "$env:Path;$dir" }

    Write-Host "Installed rocli $(& "$dir\rocli.exe" --version) to $dir"
}
