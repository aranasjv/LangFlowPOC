param(
    [string]$BaseUrl = "http://localhost:8000",
    [string]$Secret = "change-me"
)

$payloadPath = Join-Path $PSScriptRoot "..\\samples\\gitlab-push-event.json"
$payload = Get-Content -Raw $payloadPath

Invoke-RestMethod `
    -Method Post `
    -Uri "$BaseUrl/api/webhooks/gitlab" `
    -ContentType "application/json" `
    -Headers @{
        "X-Gitlab-Event" = "Push Hook"
        "X-Gitlab-Token" = $Secret
    } `
    -Body $payload
