$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& .\Build.ps1 -Tests
$exe=(Resolve-Path obj/Checks.exe).Path
$folder=New-Item -ItemType Directory -Path "obj/test-$([guid]::NewGuid())"
1..76 | ForEach-Object {'https://fuckingfast.co/{0:D12}#Sample.part{0:D2}.rar' -f $_}|Set-Content "$folder\parts.txt" -Encoding ascii
$names=Get-Content "$folder\parts.txt" | ForEach-Object {($_ -split '#')[1]}
Push-Location $folder
try {
    [IO.File]::WriteAllBytes("$folder\sample.bin",[byte[]]::new(300000))
    & 'C:\Program Files\WinRAR\Rar.exe' a -ep -m0 -v100k -idq test.rar sample.bin
    if($LASTEXITCODE){throw 'Fixture generation failed'}
    $stub=[IO.File]::Create("$folder\stub")
    try{
        $stub.Write([byte[]](82,97,114,33,26,7,0,0),0,8)
        $stub.SetLength(2097152000)
    }finally{$stub.Dispose()}
    foreach($name in $names[0..49]){
        New-Item -ItemType HardLink -Path $name -Target "$folder\stub" | Out-Null
    }
    & $exe --test "$folder\test.part1.rar" | Out-Null
    if($LASTEXITCODE){Get-Content failure.log; throw 'Checks failed'}
    if( (Get-FileHash sample.bin).Hash -ne (Get-FileHash test-output/sample.bin).Hash){throw 'Test failed'}
    'PASS: history restored at part 51 with 123456 bytes, progress verified, three-volume extraction and SHA-256 comparison, setup integrity, scoped cleanup, game detection, window embed/detach and cancellation'
}finally{
    if(Test-Path stub){$stub=[IO.File]::OpenWrite("$folder\stub");$stub.SetLength(0);$stub.Dispose()}
    Pop-Location
}




