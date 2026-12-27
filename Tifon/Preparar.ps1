param([string]$Origen="",[string]$Godot="")
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
[Environment]::CurrentDirectory=$PSScriptRoot
[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
$manifest=Get-Content -Raw Puente/manifest.json | ConvertFrom-Json
$cache=Join-Path $PSScriptRoot ".cache-puerto"
New-Item -Force -ItemType Directory -Path $cache | Out-Null
function Match-File($file,$sha){
    return (Test-Path -LiteralPath $file -PathType Leaf) -and ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -eq $sha)
}
function Download-File($url,$dst,$range=""){
    $flags=@("--fail","--silent","--show-error","--location","--retry","3","--output",$dst)
    if($range){$flags+=@("--range",$range)}
    & curl.exe @flags $url
    if($LASTEXITCODE -ne 0){throw "No se pudo descargar $dst."}
}
function Unpack-Piece($stream,$entry,$offset){
    $file=Join-Path $PSScriptRoot $entry.dest
    if(Match-File $file $entry.sha){return}
    [void]$stream.Seek([long]$entry.offset-$offset,[IO.SeekOrigin]::Begin)
    $dst=Split-Path -Parent $file
    New-Item -ItemType Directory -Force -Path $dst | Out-Null
    $packed=New-Object byte[] ([int]$entry.packed)
    $n=0
    while($n -lt $packed.Length){
        $k=$stream.Read($packed,$n,$packed.Length-$n)
        if(!$k){throw "Bloque incompleto."}
        $n+=$k
    }
    $mem=[IO.MemoryStream]::new($packed,$false)
    $out=[IO.File]::Create("$file.tmp")
    try{
        if($entry.method -eq 8){
            $dec=[IO.Compression.DeflateStream]::new($mem,[IO.Compression.CompressionMode]::Decompress)
            try{$dec.CopyTo($out)}finally{$dec.Dispose()}
        }else{$mem.CopyTo($out)}
    }finally{$out.Dispose();$mem.Dispose()}
    if(!(Match-File "$file.tmp" $entry.sha)){throw "SHA-256 incorrecto para $($entry.path)"}
    Move-Item -LiteralPath "$file.tmp" -Destination $file -Force
}
if(!$Origen){
    foreach($path in @("$PSScriptRoot\operacion-tifon-0.7.2-proyecto-completo.zip","$HOME\Downloads\operacion-tifon-0.7.2-proyecto-completo.zip")){
        if(Test-Path -LiteralPath $path){$Origen=$path;break}
    }
}
if($Origen){$Origen=(Resolve-Path $Origen).Path}
$drive="https://drive.usercontent.google.com/download?id=1fPdpCACTOZju-L13xb2aDJ_QbbdsN4ye&export=download&confirm=t"
for($i=0;$i -lt $manifest.blocks.Count;$i++){
    $group=$manifest.blocks[$i]
    $entries=@($manifest.files|Where-Object {$_.block -eq $i -and !(Match-File $_.dest $_.sha)})
    if(!$entries.Count){continue}
    $offset=[long]0
    $path=$Origen
    if(!$path){
        Write-Host "Puerto: bloque $($i+1) de $($manifest.blocks.Count)"
        $path=Join-Path $cache "bloque-$i"
        $offset=[long]$group.start
        $expected=[long]$group.end-$offset
        if(!(Test-Path $path) -or (Get-Item $path).Length -ne $expected){
            Download-File $drive $path "$offset-$([long]$group.end-1)"
        }
        if((Get-Item $path).Length -eq ([long]2431183167)){$Origen=$path;$offset=[long]0}
        elseif((Get-Item $path).Length -ne $expected){throw "Drive no entrego el bloque. Coloca el ZIP original junto a Preparar.ps1."}
    }
    $stream=[IO.File]::OpenRead($path)
    try{foreach($e in $entries){Unpack-Piece $stream $e $offset}}finally{$stream.Dispose()}
}
if(!$Godot){
    $Godot="$cache\Godot_v4.8-stable_win64_console.exe"
    $zip="$cache\Godot.zip"
    $sha="a7e86c1dcbf8a1846f5f26c3d35a2bdd222459b5fc74c52f13f4422941e38001"
    if(!(Match-File $zip $sha)){
        Download-File "https://github.com/godotengine/godot/releases/download/4.8-stable/Godot_v4.8-stable_win64.exe.zip" $zip
        if(!(Match-File $zip $sha)){throw "El conversor descargado no coincide con el SHA-256 oficial."}
    }
    Expand-Archive -LiteralPath $zip -DestinationPath $cache -Force
}
$raw=Join-Path $PSScriptRoot Raw
$models=Join-Path $PSScriptRoot Assets/Resources/Models
$yard=Join-Path $PSScriptRoot Assets/Yard
New-Item -ItemType Directory -Force -Path $models,"$PSScriptRoot\Assets\Skins" | Out-Null
Set-Content -Encoding ascii "$raw\project.godot" "config_version=5"
Copy-Item Puente/*.gd $raw -Force
foreach($job in @("models","ak105","l119a2","p2011","urgi","wear")){
    $dest=if($job -eq "wear"){$yard}else{$models}
    & $Godot --headless --path $raw -s convert.gd -- $dest $job
    if($LASTEXITCODE -ne 0){throw "Error de conversion en $job"}
}
& $Godot --headless --path $raw -s crowd.gd -- $PSScriptRoot
if($LASTEXITCODE -ne 0){throw "Error de conversion de los cuerpos"}
if(@(Get-ChildItem "$models/*.glb").Count -ne 41 -or @(Get-ChildItem "Assets/Skins/*.png").Count -ne 48 -or @(Get-ChildItem "Import/*.vat").Count -ne 8){throw "Faltan recursos convertidos."}
Set-Content "$cache\preparado" "Puerto"
Write-Host "Recursos convertidos."
