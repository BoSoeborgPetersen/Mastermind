# Builds, signs and installs Mastermind on this computer. Run it again to install a newer version.
# It signs with a certificate that it creates the first time, and makes this computer trust it.
#Requires -Version 5.1
#Requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'

$project = "$PSScriptRoot\src\Mastermind"
[xml]$manifest = Get-Content "$project\Package.appxmanifest"
$identity = $manifest.Package.Identity
$platform = @{ AMD64 = 'x64'; ARM64 = 'ARM64'; x86 = 'x86' }[$env:PROCESSOR_ARCHITECTURE]
$folder = Join-Path ([IO.Path]::GetTempPath()) "Mastermind-$([guid]::NewGuid())"
New-Item -ItemType Directory $folder | Out-Null

try {
    $certificate = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
        Where-Object { $_.Subject -eq $identity.Publisher -and $_.FriendlyName -eq 'Mastermind' -and $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date) } |
        Select-Object -First 1
    if (!$certificate) {
        $certificate = New-SelfSignedCertificate -Type CodeSigningCert -Subject $identity.Publisher -FriendlyName Mastermind `
            -KeyExportPolicy NonExportable -NotAfter (Get-Date).AddYears(5) -CertStoreLocation Cert:\CurrentUser\My
    }
    if (!(Test-Path "Cert:\LocalMachine\TrustedPeople\$($certificate.Thumbprint)")) {
        Export-Certificate -Cert $certificate -FilePath "$folder\Mastermind.cer" | Out-Null
        Import-Certificate -FilePath "$folder\Mastermind.cer" -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null
    }

    dotnet publish $project -c Release -r "win-$($platform.ToLower())" --self-contained -p:Platform=$platform `
        -p:GenerateAppxPackageOnBuild=true -p:AppxBundle=Never -p:AppxPackageDir="$folder\package\" `
        -p:AppxPackageSigningEnabled=true -p:PackageCertificateThumbprint=$($certificate.Thumbprint)
    if ($LASTEXITCODE) { throw 'The app could not be built.' }

    $packages = Get-ChildItem "$folder\package" -Recurse -Include *.msix, *.appx
    $package = @($packages | Where-Object FullName -NotMatch 'Dependencies')[0]
    $dependencies = @($packages | Where-Object FullName -Match "Dependencies\\$platform\\" | ForEach-Object FullName)

    # Windows doesn't replace a package with a different one of the same version. The app has no data to lose.
    Get-AppxPackage $identity.Name | Remove-AppxPackage
    if ($dependencies) { Add-AppxPackage $package.FullName -DependencyPath $dependencies } else { Add-AppxPackage $package.FullName }

    Write-Host "Installed Mastermind $($identity.Version). Start it from the Start menu."
}
finally {
    Remove-Item $folder -Recurse -Force
}
