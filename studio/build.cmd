@echo off
setlocal
pushd "%~dp0"
if not exist projects mkdir projects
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
