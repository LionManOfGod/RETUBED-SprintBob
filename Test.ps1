$ErrorActionPreference='Stop'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$env:DOTNET_ROLL_FORWARD='Major'
$refs=Get-ChildItem "$root\app\dotnet\shared\Microsoft.NETCore.App\10.*\*.dll"  | Where-Object Name -in 'System.Private.CoreLib.dll','System.Console.dll','System.Runtime.dll' | ForEach-Object {"-r:$($_.FullName)"}
$csc="$root\app\tools\roslyn\tasks\net6.0\bincore"
& "$root\app\dotnet\dotnet.exe" "$csc\csc.dll" -noconfig -nologo -nostdlib+ "-out:$PSScriptRoot\Test.dll" $refs "$PSScriptRoot\Numbers.cs" "$PSScriptRoot\Bob.cs" "$PSScriptRoot\Test.cs"
if ($LASTEXITCODE) {throw 'Compilation failed'}
& "$root\app\dotnet\dotnet.exe" exec --runtimeconfig "$PSScriptRoot\Test.runtimeconfig.json" "$PSScriptRoot\Test.dll"
if ($LASTEXITCODE) {throw 'Test failed'}
