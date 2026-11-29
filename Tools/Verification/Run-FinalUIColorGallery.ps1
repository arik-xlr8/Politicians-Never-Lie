param([string]$PlayerPath = 'Logs/Task6/CleanProject/Builds/FinalUIColorPolishReleaseVerification/PoliticiansNeverLie.exe')
$ErrorActionPreference = 'Stop'
$player = (Resolve-Path -LiteralPath $PlayerPath).Path
$folder = Join-Path $PWD ('Logs/FinalUIColorPolish/gallery/' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$peers = @()
try {
 foreach ($role in @('host','client')) {
  $arguments = @('-force-d3d11','-screen-fullscreen','0','-screen-width',$(if ($role -eq 'host') {'1920'} else {'1366'}),
   '-screen-height',$(if ($role -eq 'host') {'1080'} else {'768'}),'-rallyNoMicrophone','-task5Role',$role,
   '-task5Session','isolated-gallery','-finalColorGallery','yes','-task5Signals',('"'+$folder+'"'),
   '-task5Output',('"'+(Join-Path $folder ($role+'-results.txt'))+'"'),'-logFile',('"'+(Join-Path $folder ($role+'-player.log'))+'"'))
  $peers += Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle Normal -PassThru
 }
 Write-Output "Isolated timer render samples (no multiplayer session): $folder"
 $deadline = (Get-Date).AddSeconds(30)
 do { Start-Sleep -Seconds 1; if ((Get-Date) -gt $deadline) { throw 'Gallery deadline' } } until ($peers[0].HasExited -and $peers[1].HasExited)
 foreach ($role in @('host','client')) {
  $result = Join-Path $folder ($role+'-results.txt')
  if (!(Select-String -LiteralPath $result -Pattern '^PASS isolated production timer' -Quiet)) { throw "$role gallery failed" }
  Get-Content -LiteralPath $result
 }
} finally { foreach ($peer in $peers) { if (!$peer.HasExited) { Stop-Process -Id $peer.Id } } }
