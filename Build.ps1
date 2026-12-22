$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$core="$root\recompdata\mods\BepInEx\core"
$refs=Get-ChildItem "$root\recompdata\game\RETUBED_Data\Managed\*.dll","$core\BepInEx.dll","$core\0Harmony.dll" | ForEach-Object { "-r:$($_.FullName)" }
$env:DOTNET_ROLL_FORWARD='Major'
& "$root\app\dotnet\dotnet.exe" "$root\app\tools\roslyn\tasks\net6.0\bincore\csc.dll" -noconfig -nologo -nostdlib+ -target:library -optimize+ -nowarn:1701,1702 "-out:$PSScriptRoot\SprintBob.dll" $refs "$PSScriptRoot\Numbers.cs" "$PSScriptRoot\Bob.cs" "$PSScriptRoot\Plugin.cs"
if ($LASTEXITCODE) { throw 'Compilation failed' }
