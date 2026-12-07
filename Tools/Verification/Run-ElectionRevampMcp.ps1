$ErrorActionPreference='Stop'
$env:OPENAI_API_KEY='';$env:PNL_MCP_HOST_KEY=(-join ((1..64 | ForEach-Object { '{0:x}' -f (Get-Random -Minimum 0 -Maximum 16) })))
$env:TEMP='D:\PNL_Distribution\ElectionRevamp\temp';$env:TMP=$env:TEMP
$testListener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,5166)
try{$testListener.Start()}finally{$testListener.Stop()}
$base='D:\PNL_Distribution\ElectionRevamp';$server=$null
try {
 $server=Start-Process dotnet -ArgumentList "$base/Source/Tools/Verification/ElectionRevampBackendFixture/bin/Release/net9.0/Fixture.dll $base/Source/Backend/PoliticalAI" -WindowStyle Hidden -PassThru -RedirectStandardOutput "$base/Verification/mcp-fixture.log" -RedirectStandardError "$base/Verification/mcp-fixture-error.log"
 Start-Sleep -Seconds 2
 if($server.HasExited){throw 'Fixture startup failed'}
 & "$base/Source/Tools/Verification/Run-ElectionRevampSkip.ps1" -Mode mcp -Visible
 Get-Content "$base/Verification/mcp-fixture.log"
} finally {if($server -and !$server.HasExited){Stop-Process -Id $server.Id};$env:PNL_MCP_HOST_KEY=''}
