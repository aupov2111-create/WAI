# WAI local Ollama proxy
# This keeps Ollama bound to 127.0.0.1:11434 and exposes only an authenticated /api/chat endpoint.
# Run in PowerShell. The password is requested interactively and is never saved to this file.

$ErrorActionPreference = "Stop"
$username = "waiuser"
$securePassword = Read-Host "Enter the SAME strong password you will set in Netlify (input hidden)" -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
try {
    $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
}
$expected = "Basic " + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($username + ":" + $password))

$listener = [System.Net.HttpListener]::new()
$listener.Prefixes.Add("http://127.0.0.1:11435/")
try {
    $listener.Start()
} catch {
    Write-Host "Could not start local proxy on port 11435." -ForegroundColor Red
    Write-Host $_.Exception.Message
    Write-Host "If this is an access/URL reservation error, reopen PowerShell as Administrator and run this script again."
    exit 1
}

Write-Host "WAI protected local proxy is listening on http://127.0.0.1:11435/" -ForegroundColor Green
Write-Host "Only POST /api/chat is forwarded to Ollama. Press Ctrl+C to stop."
try {
    while ($listener.IsListening) {
        $context = $listener.GetContext()
        $request = $context.Request
        $response = $context.Response
        try {
            if ($request.HttpMethod -ne "POST" -or $request.Url.AbsolutePath -ne "/api/chat") {
                $response.StatusCode = 404
                $bytes = [Text.Encoding]::UTF8.GetBytes('{"error":"Not found"}')
            } elseif ($request.Headers["Authorization"] -cne $expected) {
                $response.StatusCode = 401
                $bytes = [Text.Encoding]::UTF8.GetBytes('{"error":"Unauthorized"}')
            } else {
                $reader = [IO.StreamReader]::new($request.InputStream, [System.Text.Encoding]::UTF8)
                try { $body = $reader.ReadToEnd() } finally { $reader.Dispose() }
                try {
                    $utf8Body = [System.Text.Encoding]::UTF8.GetBytes($body)
                    $upstream = Invoke-WebRequest -UseBasicParsing -Method POST -Uri "http://127.0.0.1:11434/api/chat" -ContentType "application/json; charset=utf-8" -Body $utf8Body
                    $response.StatusCode = 200
                    $bytes = [Text.Encoding]::UTF8.GetBytes([string]$upstream.Content)
                } catch {
                    $response.StatusCode = 502
                    $safeError = $_.Exception.Message.Replace('"', "'")
                    $bytes = [Text.Encoding]::UTF8.GetBytes('{"error":"Ollama request failed: ' + $safeError + '"}')
                }
            }
            $response.ContentType = "application/json; charset=utf-8"
            $response.ContentLength64 = $bytes.Length
            $response.OutputStream.Write($bytes, 0, $bytes.Length)
        } catch {
            Write-Host ("Request error: " + $_.Exception.Message) -ForegroundColor Red
            try { $response.StatusCode = 500 } catch {}
        } finally {
            $response.Close()
        }
    }
} finally {
    $listener.Stop()
    $listener.Close()
    $password = $null
    Write-Host "WAI proxy stopped."
}
