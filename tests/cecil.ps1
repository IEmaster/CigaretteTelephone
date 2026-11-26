$g=Join-Path $env:PROBABLY_STOLEN_PATH 'Probably Stolen_Data/Managed'
[void][Reflection.Assembly]::LoadFrom("$g\Unity.Burst.Cecil.dll")
$a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$g\Assembly-CSharp.dll")
function api($n,$pattern='.') { $t=$a.MainModule.GetType($n); $t.Methods | ? Name -match $pattern | % {"$($_.IsPublic) $($_.IsStatic) $($_.FullName) [$($_.Parameters.Name -join ',')]"} }
function il($n,$pattern) { $a.MainModule.GetType($n).Methods | ? Name -match $pattern | % {$_.FullName; $_.Body.Instructions | % ToString} }
