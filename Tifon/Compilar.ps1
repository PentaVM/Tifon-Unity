param([string]$Editor=$env:UNITY_EDITOR)
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
if(!$Editor){
    $Editor=Get-ChildItem "$env:ProgramFiles\Unity\Hub\Editor\6000.0.*\Editor\Unity.exe" -ErrorAction SilentlyContinue |
      Where-Object {Test-Path (Join-Path $_.DirectoryName "Data\PlaybackEngines\AndroidPlayer")} |
      Sort-Object {$_.VersionInfo.FileVersionRaw} -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if(!$Editor -or !(Test-Path $Editor)){throw "Falta Unity 6.0 LTS con Android Build Support, SDK, NDK y OpenJDK. Activa el editor en Unity Hub."}
if(!(Test-Path ".cache-puerto/preparado")){& "$PSScriptRoot\Preparar.ps1"}
$log=Join-Path $PSScriptRoot "Unity-Android.log"
$argsBuild='-batchmode -quit -projectPath "'+$PSScriptRoot+'" -buildTarget Android -executeMethod PuertoBuild.Android -logFile "'+$log+'"'
$p=Start-Process -FilePath $Editor -ArgumentList $argsBuild -PassThru -Wait
if($p.ExitCode -ne 0 -or !(Test-Path "Build/Tifon_Puerto_URP.apk")){
    if(Test-Path $log){Get-Content $log -Tail 32}
    throw "No se genero el APK. Revisa Unity-Android.log."
}
Get-Item "Build/Tifon_Puerto_URP.apk" | Format-List
