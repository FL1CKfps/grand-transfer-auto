param([switch]$Tests)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$package='obj\webview.zip'
New-Item -ItemType Directory -Force obj,dist | Out-Null
if (!(Test-Path $package)) {
    Invoke-WebRequest 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg' -OutFile $package -UseBasicParsing
}
if ((Get-FileHash $package).Hash -ne 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74') {throw 'WebView2 package hash mismatch'}
tar.exe -xf $package -C obj LICENSE.txt NOTICE.txt build/native/x64/WebView2Loader.dll lib/net462/Microsoft.Web.WebView2.Core.dll lib/net462/Microsoft.Web.WebView2.WinForms.dll
if ($LASTEXITCODE) {throw 'SDK extraction failed'}
$refs=foreach($dll in Get-ChildItem obj/lib/net462/*.dll){"/r:$($dll.FullName)"}
$resources=foreach($file in Get-Item obj/lib/net462/*.dll,obj/build/native/x64/WebView2Loader.dll,obj/LICENSE.txt,obj/NOTICE.txt,releases.txt){"/resource:$($file.FullName),$($file.Name)"}
$flags=@("/out:dist/GrandTransferAuto-1.4.0.exe")
if($Tests){$flags=@("/define:TESTS","/out:obj/Checks.exe","InstallTests.cs")}
& "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll /nologo /optimize+ /target:winexe /win32icon:app.ico /resource:app.ico,app.ico /platform:x64 @flags @refs @resources Launcher.cs Setup.cs Queue.cs Transfer.cs Dashboard.cs Finish.cs Packages.cs History.cs DefaultQueue.cs InstallFiles.cs Installation.cs WizardHost.cs Follow.cs
if ($LASTEXITCODE) {throw 'Build failed'}
