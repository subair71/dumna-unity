$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$editor = $env:UNITY_EDITOR
if (!$editor) { $editor = "$env:ProgramFiles\Unity\Hub\Editor\6000.0.38f1\Editor\Unity.exe" }
if (!(Test-Path $editor)) { throw "Set UNITY_EDITOR to the activated Unity 6 executable with Android Build Support." }
New-Item -ItemType Directory -Path Builds -Force | Out-Null
$log = Join-Path $PWD 'Builds\android.log'
$argsList = "-batchmode -quit -nographics -projectPath `"$PWD`" -buildTarget Android -executeMethod DumnaBuild.Android -logFile `"$log`""
$proc = Start-Process -FilePath $editor -ArgumentList $argsList -Wait -PassThru
if ($proc.ExitCode -ne 0 -or !(Test-Path Builds\Dumna-Shola.apk)) {
 if (Test-Path $log) { Get-Content $log -Tail 70 }
 throw 'Android build failed. See Builds/android.log.'
}
Resolve-Path Builds\Dumna-Shola.apk
