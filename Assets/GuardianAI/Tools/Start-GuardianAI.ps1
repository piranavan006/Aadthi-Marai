param([string]$InstallRoot = 'D:\AadthiGuardianAI')
$ErrorActionPreference = 'Stop'
$exe = Join-Path $InstallRoot 'ollama-cpu\ollama.exe'
if (!(Test-Path -LiteralPath $exe)) { throw "Guardian AI installation not found at $InstallRoot. Pass -InstallRoot with the installed location." }
$env:OLLAMA_MODELS = Join-Path $InstallRoot 'models'
$env:OLLAMA_HOST = '127.0.0.1:11434'
$env:OLLAMA_NO_CLOUD = '1'
try {
    $tags = Invoke-RestMethod -Uri 'http://127.0.0.1:11434/api/tags' -TimeoutSec 2
    if ($tags.models.name -contains 'llama3.2:3b') { Write-Output 'Guardian local AI is ready.'; exit 0 }
    throw 'An Ollama service is already running but does not have llama3.2:3b. Use that service to install the model or stop it before starting the Guardian installation.'
} catch {
    if ($_.Exception.Message -like 'An Ollama service*') { throw }
}
$server = Start-Process -FilePath $exe -ArgumentList 'serve' -WorkingDirectory $InstallRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $InstallRoot 'server-output.log') -RedirectStandardError (Join-Path $InstallRoot 'server-error.log')
$server.Id | Set-Content -LiteralPath (Join-Path $InstallRoot 'server.pid')
for ($attempt = 0; $attempt -lt 30; $attempt++) {
    Start-Sleep -Milliseconds 500
    try {
        $tags = Invoke-RestMethod -Uri 'http://127.0.0.1:11434/api/tags' -TimeoutSec 2
        if ($tags.models.name -contains 'llama3.2:3b') { Write-Output 'Guardian local AI is ready.'; exit 0 }
        throw 'Local service started, but llama3.2:3b is missing from its model directory.'
    } catch {
        if ($_.Exception.Message -like 'Local service started*') { throw }
        if ($server.HasExited) { throw "Ollama stopped. Check $InstallRoot\server-error.log." }
    }
}
throw "Ollama did not become ready. Check $InstallRoot\server-error.log."
