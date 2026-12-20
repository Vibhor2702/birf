# Serves a WebGL build on this PC only.
#   powershell -ExecutionPolicy Bypass -File Tools\serve.ps1 -Root Builds\WebGL-dev -Port 8123
param([string]$Root = "Builds\WebGL", [int]$Port = 8123)

$Root = (Resolve-Path $Root).Path.TrimEnd('\') + '\'
$mime = @{
    '.html' = 'text/html'; '.js' = 'application/javascript'; '.css' = 'text/css'; '.wasm' = 'application/wasm'
    '.json' = 'application/json'; '.png' = 'image/png'; '.jpg' = 'image/jpeg'; '.ico' = 'image/x-icon'
}
$listener = New-Object System.Net.HttpListener
$listener.Prefixes.Add("http://localhost:$Port/")
$listener.Start()
Write-Output "Serving $Root at http://localhost:$Port/"

while ($listener.IsListening) {
    $ctx = $listener.GetContext()
    try {
        $rel = [Uri]::UnescapeDataString($ctx.Request.Url.AbsolutePath).TrimStart('/')
        if ($rel -eq '') { $rel = 'index.html' }
        $file = [IO.Path]::GetFullPath((Join-Path $Root $rel))
        $inside = $file.StartsWith($Root, [StringComparison]::OrdinalIgnoreCase)
        if ($inside -and (Test-Path -LiteralPath $file -PathType Leaf)) {
            $type = $mime[[IO.Path]::GetExtension($file).ToLower()]
            if (-not $type) { $type = 'application/octet-stream' }
            $ctx.Response.ContentType = $type
            $ctx.Response.Headers.Add('Cache-Control', 'no-store')
            $bytes = [IO.File]::ReadAllBytes($file)
            $ctx.Response.ContentLength64 = $bytes.Length
            $ctx.Response.OutputStream.Write($bytes, 0, $bytes.Length)
        }
        else { $ctx.Response.StatusCode = 404 }
    }
    catch { Write-Output "request failed: $_" }
    finally { $ctx.Response.Close() }
}
