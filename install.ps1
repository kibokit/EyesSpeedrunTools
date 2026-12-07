param(
 [string]$GamePath=(Join-Path ([Environment]::GetFolderPath('Desktop')) 'eyes-2.2-windows'),
 [string]$CecilPath='', [switch]$BuildOnly, [switch]$CompileFromSource, [string]$BuildPath=''
)
$ErrorActionPreference='Stop'
$GamePath=(Resolve-Path -LiteralPath $GamePath).Path
$managed=Join-Path $GamePath 'eyes-2.2-windows_Data\Managed'
function Assert-Closed { if(Get-Process -Name 'eyes-2.2-windows' -ErrorAction SilentlyContinue){throw 'Close Eyes before updating files.'} }
Assert-Closed
$unity=Join-Path $managed 'UnityEngine.dll'
if(!(Test-Path -LiteralPath (Join-Path $GamePath 'eyes-2.2-windows.exe')) -or !(Test-Path -LiteralPath $unity)){throw 'Invalid Eyes game path.'}
if((Get-FileHash -LiteralPath $unity -Algorithm SHA256).Hash.ToLowerInvariant() -ne '36eaf3144bc51d7bb6e1f7913cb26c0d039fe250df56da4f56d68166c8e81f40'){throw 'Unsupported Unity version; use Eyes 2.2 Windows.'}
foreach($f in @('EyesModRuntime.dll','EyesModAPI.dll')){if(!(Test-Path -LiteralPath (Join-Path $managed $f))){throw 'Install Eyes Mod Suite 1.0.0-rc.1 (or compatible 0.9.0) first.'}}
if([Reflection.AssemblyName]::GetAssemblyName((Join-Path $managed 'EyesModRuntime.dll')).Version.ToString() -ne '0.3.0.0'){throw 'This upgrade requires Loader 0.3.0 from a compatible Eyes Mod Suite.'}
$out=if($BuildPath){[IO.Path]::GetFullPath($BuildPath)}else{Join-Path $PSScriptRoot ('build-'+[Guid]::NewGuid().ToString('N'))}
New-Item -ItemType Directory -Path $out -ErrorAction Stop|Out-Null
$runtime=Join-Path $out 'EyesModRuntime.dll'; $mod=Join-Path $out 'SpeedrunTools.dll'
$bin=Join-Path $PSScriptRoot 'bin'
$prebuilt=(Test-Path -LiteralPath $bin -PathType Container) -and !$CompileFromSource
if($prebuilt){
    & (Join-Path $PSScriptRoot 'verify-binaries.ps1') -Source $bin -Destination $out -Names @('EyesModRuntime.dll','SpeedrunTools.dll','GenerationTests.exe','Patcher.exe')
    Write-Host 'Using prebuilt Speedrun Tools components.'
    & (Join-Path $out 'GenerationTests.exe')
    if($LASTEXITCODE -ne 0){throw 'Generation tests failed; game untouched.'}
}else{
$comp=@('Microsoft.NET\Framework\v3.5\csc.exe','Microsoft.NET\Framework\v4.0.30319\csc.exe','Microsoft.NET\Framework64\v4.0.30319\csc.exe')|ForEach-Object{Join-Path $env:WINDIR $_}|Where-Object{Test-Path -LiteralPath $_}|Select-Object -First 1
$desktop=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if(!$comp -or !(Test-Path -LiteralPath $desktop)){throw 'Windows .NET Framework C# compiler not found.'}
$flags=@('/nologo','/noconfig','/nostdlib+','/target:library','/platform:x86','/langversion:Default','/optimize+')
$refs=@();foreach($f in @('mscorlib.dll','System.dll','UnityEngine.dll','Assembly-UnityScript.dll','Assembly-UnityScript-firstpass.dll','Assembly-CSharp-firstpass.dll','Assembly-CSharp.dll','Boo.Lang.dll','UnityScript.Lang.dll','EyesModAPI.dll')){ $p=Join-Path $managed $f;if(!(Test-Path -LiteralPath $p)){throw "Missing: $p"};$refs+="/reference:$p" }
$rtrefs=@(
 ('/reference:' + (Join-Path $managed 'mscorlib.dll'))
 ('/reference:' + (Join-Path $managed 'System.dll'))
 ('/reference:' + $unity)
)
if($rtrefs.Count -ne 3){throw 'Internal error: expected 3 runtime reference arguments.'}
Write-Host "Game: $GamePath`nCompiler: $comp`nEyes Speedrun Tools 1.0.3 preview by Kibokit"
& $comp @flags @rtrefs "/out:$runtime" (Join-Path $PSScriptRoot 'Runtime.cs')
if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $runtime)){throw 'Runtime build failed; game untouched.'}
$sources=@('Generation.cs','Runs.cs','Speedrun.cs','NativeUI.cs')|ForEach-Object{Join-Path $PSScriptRoot $_}
& $comp @flags @refs "/reference:$runtime" "/out:$mod" @sources
if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $mod)){throw 'Mod build failed; game untouched.'}
# Run pure generation/search tests on the desktop CLR, separate from old Unity Mono.
$test=Join-Path $out 'GenerationTests.exe'
& $desktop /nologo /target:exe "/out:$test" (Join-Path $PSScriptRoot 'Generation.cs') (Join-Path $PSScriptRoot 'Runs.cs') (Join-Path $PSScriptRoot 'GenerationTests.cs')
if($LASTEXITCODE -ne 0){throw 'Generation tests failed to compile.'}
& $test
if($LASTEXITCODE -ne 0){throw 'Generation tests failed; game untouched.'}
}
$cecil=Join-Path $out 'Mono.Cecil.dll'
if($CecilPath){Copy-Item -LiteralPath (Resolve-Path -LiteralPath $CecilPath).Path -Destination $cecil}
else {
 $existing=Join-Path $PSScriptRoot 'tools\Mono.Cecil.dll'
 if(Test-Path -LiteralPath $existing){Copy-Item -LiteralPath $existing -Destination $cecil}
 else {Write-Host 'Downloading pinned Mono.Cecil 0.11.5 (installer only)...';[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12;$pkg=Join-Path $out 'cecil.zip';$unpack=Join-Path $out 'cecil';try{Invoke-WebRequest -UseBasicParsing -Uri 'https://api.nuget.org/v3-flatcontainer/mono.cecil/0.11.5/mono.cecil.0.11.5.nupkg' -OutFile $pkg;Expand-Archive -LiteralPath $pkg -DestinationPath $unpack;Copy-Item -LiteralPath (Join-Path $unpack 'lib\net40\Mono.Cecil.dll') -Destination $cecil}catch{throw "Mono.Cecil download failed; use -CecilPath with existing net40 Mono.Cecil.dll. $_"}}
}
$patcher=Join-Path $out 'Patcher.exe';$patched=Join-Path $out 'patched'
if(!$prebuilt){
& $desktop /nologo /target:exe /platform:anycpu "/reference:$cecil" "/out:$patcher" (Join-Path $PSScriptRoot 'Patcher.cs')
if($LASTEXITCODE -ne 0){throw 'Patcher compilation failed.'}
}
& $patcher $runtime (Join-Path $managed 'Assembly-UnityScript.dll') (Join-Path $managed 'Assembly-CSharp-firstpass.dll') $patched
if($LASTEXITCODE -ne 0){throw 'Patching failed; game untouched.'}
if($BuildOnly){Write-Host "Build, tests and patching succeeded. Game untouched. Output: $out" -ForegroundColor Green;return}
Assert-Closed
$items=@(
 @{Relative='eyes-2.2-windows_Data\Managed\EyesModRuntime.dll';Source=$runtime},
 @{Relative='Mods\SpeedrunTools.dll';Source=$mod},
 @{Relative='Mods\SpeedrunTools.modinfo';Source=(Join-Path $PSScriptRoot 'SpeedrunTools.modinfo')},
 @{Relative='Mods\SpeedrunTools.modsettings';Source=(Join-Path $PSScriptRoot 'SpeedrunTools.modsettings')},
 @{Relative='eyes-2.2-windows_Data\Managed\Assembly-UnityScript.dll';Source=(Join-Path $patched 'Assembly-UnityScript.dll')}
)
$base=Join-Path $GamePath 'ModBackups';New-Item -ItemType Directory -Force -Path $base|Out-Null
$backup=Join-Path $base ('Speedrun-'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff')+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8));New-Item -ItemType Directory -Path $backup|Out-Null
$records=@();foreach($item in $items){$dest=Join-Path $GamePath $item.Relative;$saved=Join-Path $backup $item.Relative;$exists=Test-Path -LiteralPath $dest -PathType Leaf;if($exists){New-Item -ItemType Directory -Force -Path (Split-Path -Parent $saved)|Out-Null;Copy-Item -LiteralPath $dest -Destination $saved};$records+=[pscustomobject]@{Relative=$item.Relative;Existed=$exists;InstalledHash=(Get-FileHash -LiteralPath $item.Source -Algorithm SHA256).Hash}}
ConvertTo-Json -InputObject @($records) -Depth 3|Set-Content -LiteralPath (Join-Path $backup 'manifest.json') -Encoding UTF8
try{foreach($item in $items){$dest=Join-Path $GamePath $item.Relative;New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dest)|Out-Null;Copy-Item -LiteralPath $item.Source -Destination $dest -Force};Set-Content -LiteralPath (Join-Path $base 'Speedrun-latest.txt') -Value (Split-Path -Leaf $backup) -Encoding UTF8}
catch{$failure=$_;foreach($r in $records){try{$dest=Join-Path $GamePath $r.Relative;if($r.Existed){Copy-Item -LiteralPath (Join-Path $backup $r.Relative) -Destination $dest -Force}elseif(Test-Path -LiteralPath $dest){Remove-Item -LiteralPath $dest -Force}}catch{Write-Warning "Manual restore required: $($r.Relative): $_"}};throw $failure}
Write-Host "Installed Eyes Speedrun Tools by Kibokit. Backup: $backup`nStart Eyes and open Speedrun next to Mods." -ForegroundColor Green
