# PowerShell 7. Build Release first. Default: isolated SQLite.
param([switch]$MySql, [int]$Port = 5187)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'UniversiteRestApi'
$dll = Join-Path $project 'bin/Release/net10.0/UniversiteRestApi.dll'
if (!(Test-Path -LiteralPath $dll)) { throw 'Compilez d''abord UniversiteRestApi en Release.' }
$base = "http://127.0.0.1:$Port"
$temp = Join-Path ([IO.Path]::GetTempPath()) ('universite-ch7-' + [guid]::NewGuid().ToString('N'))
$dbFile = $temp + '.db'
$password = if($MySql) { $env:Demo__Password } else { 'Tde!1' + [guid]::NewGuid().ToString('N') }
if (!$password) { throw 'Pour MySQL, configurez Demo__Password dans cette session uniquement.' }

function Call($method, $path, $want, $body = $null, $token = $null) {
    $request = @{ Uri = "$base$path"; Method = $method; SkipHttpErrorCheck = $true; TimeoutSec = 10 }
    if ($null -ne $body) { $request.Body = ($body | ConvertTo-Json -Compress); $request.ContentType = 'application/json' }
    if ($token) { $request.Headers = @{ Authorization = "Bearer $token" } }
    $result = Invoke-WebRequest @request
    if ([int]$result.StatusCode -ne $want) { throw "$method $path : $($result.StatusCode), attendu $want." }
    Write-Host "$method $path : $want"
    if ($result.Headers['Content-Type'] -match 'json' -and $result.Content) { return ($result.Content | ConvertFrom-Json) }
}
function Start-Api {
    $si = [Diagnostics.ProcessStartInfo]::new('dotnet')
    $si.UseShellExecute = $false
    $si.WorkingDirectory = $project
    $si.CreateNoWindow = $true
    $si.ArgumentList.Add($dll)
    $si.Environment['ASPNETCORE_ENVIRONMENT'] = 'Development'
    $si.Environment['ASPNETCORE_URLS'] = $base
    $si.Environment['Database__SeedDemo'] = 'true'
    $si.Environment['Database__Provider'] = $(if($MySql){'MySql'}else{'Sqlite'})
    $si.Environment['Demo__Password'] = $password
    if (!$MySql) { $si.Environment['ConnectionStrings__SqliteConnection'] = "Data Source=$dbFile" }
    $child = [Diagnostics.Process]::Start($si)
    try {
        for ($i=0; $i -lt 50; $i++) {
            if ($child.HasExited) { throw "Échec au démarrage de l''API ($($child.ExitCode))." }
            try {
                $probe = Invoke-WebRequest "$base/swagger/v1/swagger.json" -SkipHttpErrorCheck -TimeoutSec 2
                if ([int]$probe.StatusCode -eq 200) { return $child }
            } catch {}
            Start-Sleep -Milliseconds 250
        }
        throw 'Swagger indisponible après le démarrage.'
    } catch { if (!$child.HasExited) { $child.Kill(); $child.WaitForExit() }; throw }
}

$child = $null
try {
    $child = Start-Api
    $swagger = Call GET /swagger/v1/swagger.json 200
    if (!$swagger.paths.'/api/account/login' -or $swagger.components.securitySchemes.bearer.scheme -ne 'bearer') {
        throw 'La connexion ou l''autorisation Bearer n''apparaît pas dans Swagger.'
    }
    $info = @{ email = 'inconnu@example.test'; password = $password }
    $null = Call POST /api/account/login 401 $info
    $staff = Call POST /api/account/login 200 @{ email = 'scolarite@example.test'; password = $password }
    $manager = Call POST /api/account/login 200 @{ email = 'responsable@example.test'; password = $password }
    $student = Call POST /api/account/login 200 @{ email = 'antoine.dupont@example.test'; password = $password }
    $jwtPayload = $student.token.Split('.')[1].Replace('-', '+').Replace('_', '/')
    $jwtPayload = $jwtPayload.PadRight([int]([math]::Ceiling($jwtPayload.Length / 4) * 4), '=')
    $myId = ([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($jwtPayload)) | ConvertFrom-Json).etudiant_id
    if (!$myId) { throw 'Le compte de démonstration n''est pas relié à un étudiant.' }
    $otherId = [int]$myId + 1
    $null = Call GET "/api/etudiant/complet/$myId" 401
    $null = Call GET "/api/etudiant/complet/$otherId" 403 $null $student.token
    $details = Call GET "/api/etudiant/complet/$myId" 200 $null $student.token
    if (!$details.parcours -or !$details.notes -or !$details.notes[0].ue.numeroUe) { throw 'Parcours, notes ou UE manquants.' }
    $null = Call GET "/api/etudiant/complet/$otherId" 200 $null $manager.token
    $null = Call GET /api/etudiant/complet/999999999 404 $null $staff.token
    $entry = @{numEtud='TEST-CH7'; nom='Exemple'; prenom='Test'; email='test-ch7@example.test'}
    $null = Call POST /api/etudiant 401 $entry
    $null = Call POST /api/etudiant 403 $entry $student.token
    if (!$MySql) { $null = Call POST /api/etudiant 201 $entry $staff.token }
    $child.Kill(); $child.WaitForExit()
    $child = Start-Api
    $staff = Call POST /api/account/login 200 @{ email = 'scolarite@example.test'; password = $password }
    $null = Call GET "/api/etudiant/complet/$myId" 200 $null $staff.token
} finally {
    if ($child -and !$child.HasExited) { $child.Kill(); $child.WaitForExit() }
    foreach($path in @($dbFile, "$dbFile-wal", "$dbFile-shm")) {
        if ((Split-Path $path) -eq (Split-Path $temp) -and (Test-Path -LiteralPath $path)) { Remove-Item -LiteralPath $path }
    }
}