$ErrorActionPreference='Stop'
$root='D:/PNL_Distribution/M3'
$oldKey=$env:PNL_MCP_HOST_KEY;$service=$null;$player=$null
try {
 if(Get-NetTCPConnection -LocalPort 5166 -State Listen -ErrorAction SilentlyContinue){throw 'Existing service preserved; port 5166 busy'}
 $bytes=New-Object byte[] 32;$rng=[Security.Cryptography.RandomNumberGenerator]::Create();$rng.GetBytes($bytes);$rng.Dispose()
 $env:PNL_MCP_HOST_KEY=([BitConverter]::ToString($bytes)).Replace('-','')
 $service=Start-Process dotnet -ArgumentList ('"'+$root+'/BackendFinal/PoliticalAI.dll"') -WorkingDirectory ($root+'/BackendFinal') -WindowStyle Hidden -PassThru -RedirectStandardOutput "$PWD/Logs/M3/published-backend.log" -RedirectStandardError "$PWD/Logs/M3/published-backend-error.log"
 $ready=$false;$end=[DateTime]::UtcNow.AddSeconds(15)
 while(!$ready -and [DateTime]::UtcNow -lt $end){if($service.HasExited){throw 'Published backend exited'};try{$ready=(Invoke-RestMethod http://127.0.0.1:5166 -TimeoutSec 1).model -eq 'llama3.1:8b'}catch{};Start-Sleep -Milliseconds 100}
 if(!$ready){throw 'Published backend unavailable'}
 $hostHeaders=@{'X-PNL-Host-Key'=$env:PNL_MCP_HOST_KEY}
 function Post($path,$body,$headers){Invoke-RestMethod ('http://127.0.0.1:5166'+$path) -Method Post -Headers $headers -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes(($body|ConvertTo-Json -Depth 12))) -TimeoutSec 5}
 $sid=[Guid]::NewGuid().ToString('N')
 $caps=Post '/api/live/open' @{sessionId=$sid;playerOne=1;playerTwo=2} $hostHeaders
 $scores=@{communist=0;capitalist=0;liberal=0;socialist=0;democrat=0;fascist=0}
 $snapshot=@{sessionId=$sid;revision=1;city=$null;players=@(@{networkId=1;name='Host';established=$false;overall=$scores},@{networkId=2;name='Client';established=$false;overall=$scores});phase=@{name='Lobby';speaker=0;counterpropagandist=0;remainingSeconds=0;speechIndex=-1};events=@()}
 $null=Post '/api/live/publish' $snapshot $hostHeaders
 $result=Post '/api/live/query' @{tool='search_game_knowledge';query='Sosyalizm socialism';revision=1} @{Authorization=('Bearer '+$caps.one)}
 if(!$result.gameplayRulesApproved -or $result.isTestData -or !($result.passages|Where-Object document -eq 'Approved/socialism-v1.md')){throw 'Published approved retrieval failed'}
 try { $null=Post '/api/commander/propose-phone' @{question='Phone suggestion'} @{Authorization=('Bearer '+$caps.one)};throw 'Plan accepted in lobby' }
 catch { if(!$_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne 409){throw} }
 $null=Post '/api/live/close'  @{sessionId=$sid} $hostHeaders
 $env:PNL_MCP_HOST_KEY=$null
 $player=Start-Process ($root+'/Release/PoliticiansNeverLie.exe') -ArgumentList @('-batchmode','-nographics','-rallyNoMicrophone','-logFile',('"'+$PWD+'/Logs/M3/clean-release-startup.log"')) -WindowStyle Hidden -PassThru
 $end=[DateTime]::UtcNow.AddSeconds(8)
 while([DateTime]::UtcNow -lt $end){if($player.HasExited){throw 'Clean Release exited unexpectedly'};Start-Sleep -Milliseconds 250}
 if(Select-String -LiteralPath Logs/M3/clean-release-startup.log -Pattern 'NullReferenceException|MissingMethodException|TypeLoadException|error CS' -Quiet){throw 'Clean Release startup error'}
 @('PASS published BackendFinal health and authenticated approved RAG through actual MCP SDK.','PASS published proposal endpoint rejects Lobby with HTTP 409 before inference.','PASS clean Release headless startup for eight seconds; no temporary drivers invoked.','No model inference or gameplay scoring requested.')|Set-Content Logs/M3/published-smoke.txt
 Get-Content Logs/M3/published-smoke.txt
} finally {
 if($player -and !$player.HasExited){Stop-Process -Id $player.Id}
 if($service -and !$service.HasExited){Stop-Process -Id $service.Id}
 $env:PNL_MCP_HOST_KEY=$oldKey
}
