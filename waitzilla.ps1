# Called by an AI agent's hooks (JSON with a session id on stdin) or by start.cmd / stop.cmd.
# Prints nothing: agents add a hook's output to the conversation.
param([Parameter(Mandatory)][ValidateSet('start', 'stop', 'stopall')][string]$Action, [switch]$Manual)

$stateDir = Join-Path $env:TEMP 'claude-dance-overlay'
[void][IO.Directory]::CreateDirectory($stateDir)

$id = 'manual'
if (-not $Manual -and [Console]::IsInputRedirected) {
    try { $msg = (New-Object IO.StreamReader([Console]::OpenStandardInput(), [Text.Encoding]::UTF8)).ReadToEnd() | ConvertFrom-Json; $s = @($msg.session_id, $msg.sessionId, $msg.conversation_id) | Where-Object { $_ } | Select-Object -First 1; if ($s) { $id = $s -replace '[^\w-]', '' } } catch { }
}
$marker = Join-Path $stateDir "$id.on"
# Same places, in the same order, as the app looks for its settings.
$data = @($env:WAITZILLA_DATA, $PSScriptRoot, "$env:LOCALAPPDATA\Waitzilla", "$env:LOCALAPPDATA\DanceApp") | Where-Object { $_ -and (Test-Path (Join-Path $_ 'config.json')) } | Select-Object -First 1
$cfg = $null; if ($data) { try { $cfg = Get-Content (Join-Path $data 'config.json') -Raw -Encoding UTF8 | ConvertFrom-Json } catch { } }
if ($Action -eq 'start' -and -not $Manual -and $cfg.auto -eq $false) { exit 0 }
# Optional trigger word: a whole word, any letter case. Only the message sent to the agent is looked at, and nothing is stored.
if ($Action -eq 'start' -and -not $Manual -and $cfg.trigger -and "$($msg.prompt)" -notmatch ('(?<![\p{L}\p{M}\p{N}])' + [regex]::Escape($cfg.trigger) + '(?![\p{L}\p{M}\p{N}])')) { exit 0 }

switch ($Action) {
    'start' {
        [IO.File]::WriteAllText($marker, '')
        Start-Process (Join-Path $PSScriptRoot 'Waitzilla.exe') -ArgumentList '--overlay'
    }
    'stop' { Remove-Item $marker -ErrorAction SilentlyContinue }
    'stopall' { Remove-Item (Join-Path $stateDir '*.on') -ErrorAction SilentlyContinue }
}
exit 0
