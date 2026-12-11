[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [ValidateSet('health', 'state', 'notify', 'timer', 'pomodoro', 'media')]
    [string]$Command = 'health',

    [string]$Title = 'WithNotch',
    [string]$Body = '',
    [string]$Source = 'PowerShell',
    [ValidateSet('info', 'success', 'warning', 'error')]
    [string]$Level = 'info',

    [string]$Label = 'Temporizador',
    [int]$Seconds = 0,
    [double]$Minutes = 0,

    [string]$Action = 'toggle',
    [int]$Position = 0,

    [int]$Port = 43110,
    [string]$Token = ''
)

$ErrorActionPreference = 'Stop'
$base = "http://127.0.0.1:$Port"
$headers = @{}
if (-not [string]::IsNullOrWhiteSpace($Token)) {
    $headers['X-WithNotch-Token'] = $Token
}

function Invoke-WithNotch {
    param(
        [string]$Method,
        [string]$Path,
        [object]$Payload
    )

    $params = @{
        Uri         = "$base$Path"
        Method      = $Method
        Headers     = $headers
        TimeoutSec  = 10
        ErrorAction = 'Stop'
    }

    if ($null -ne $Payload) {
        $params['ContentType'] = 'application/json; charset=utf-8'
        $params['Body'] = ($Payload | ConvertTo-Json -Compress -Depth 5)
    }

    $response = Invoke-RestMethod @params
    if ($null -ne $response) {
        $response | ConvertTo-Json -Depth 8
    }
    else {
        '{"ok":true}'
    }
}

try {
    switch ($Command) {
        'health' {
            Invoke-WithNotch -Method Get -Path '/health' -Payload $null
        }
        'state' {
            Invoke-WithNotch -Method Get -Path '/state' -Payload $null
        }
        'notify' {
            $text = if ($Body) { $Body } else { 'Notificación desde PowerShell' }
            Invoke-WithNotch -Method Post -Path '/notify' -Payload @{
                title  = $Title
                body   = $text
                source = $Source
                level  = $Level
            }
        }
        'timer' {
            $payload = @{ label = $Label }
            if ($Seconds -gt 0) {
                $payload.seconds = $Seconds
            }
            elseif ($Minutes -gt 0) {
                $payload.minutes = $Minutes
            }
            else {
                throw 'Indica -Seconds o -Minutes para crear un temporizador.'
            }

            Invoke-WithNotch -Method Post -Path '/timer' -Payload $payload
        }
        'pomodoro' {
            Invoke-WithNotch -Method Post -Path '/pomodoro' -Payload @{ action = $Action }
        }
        'media' {
            $payload = @{ action = $Action }
            if ($Position -gt 0) {
                $payload.seconds = $Position
            }

            Invoke-WithNotch -Method Post -Path '/media' -Payload $payload
        }
    }
}
catch {
    Write-Error "No se pudo contactar con WithNotch en $base. ¿Está en ejecución? Detalle: $($_.Exception.Message)"
    exit 1
}
