@echo off
setlocal
pushd "%~dp0"
if not exist projects mkdir projects
powershell.exe -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; $f='setup\WeLearn.Helper.exe'; if(![IO.File]::Exists($f)){[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; (New-Object Net.WebClient).DownloadFile('https://github.com/jhl337/Auto_WeLearn/releases/download/v1.0b/WeLearn.Helper.exe',$f)}; if([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($f))).Replace('-','') -ne 'd35b6d260cc56b3a9ae406311cb8946ffb437caeaff89f4ba05c1e72672cc11b'){throw 'Unexpected Auto_WeLearn binary'}" || goto failed
if not exist projects\plugins\Auto_WeLearn mkdir projects\plugins\Auto_WeLearn
copy /Y setup\WeLearn.Helper.exe projects\plugins\Auto_WeLearn\WeLearn.Helper.exe >nul || goto failed
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /codepage:65001 /target:library ModelStore.cs || goto failed
"%CSC%" /nologo /codepage:65001 /target:library /out:ProjectHost.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll ProjectFiles.cs ProjectHost.cs Runtime.cs ProjectRunner.cs Desk.cs AutoWeLearn.cs || goto failed
copy /Y studio_desk.py projects\studio_desk.py >nul
copy /Y studio_console.py projects\studio_console.py >nul
copy /Y studio-schema.sql projects\studio-schema.sql >nul
copy /Y studio-java.args projects\studio-java.args >nul
"%CSC%" /nologo /platform:x64 /codepage:65001 /r:Mono.Cecil.dll /r:ModelStore.dll /r:ProjectHost.dll /r:System.IO.Compression.dll BuildProjects.cs || goto failed
BuildProjects.exe || goto failed
ISCC.exe /Qp "setup\Projects.iss" || goto failed
echo Build complete.
popd
exit /b 0
:failed
popd
exit /b 1
