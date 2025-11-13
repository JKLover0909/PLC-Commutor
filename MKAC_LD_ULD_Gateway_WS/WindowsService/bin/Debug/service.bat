@Echo Off
Set ServiceName=ServiceName
Set FileName=WindowsService.exe

:: Check service name has installed

if SC QUERY %ServiceName% > NUL
(
echo %ServiceName% is EXISTS
:: If the service is exists => Remove service
@REM echo Remove %ServiceName% in Service.msc
@REM sc stop %ServiceName%
@REM sc delete %ServiceName%
)
else
(
echo %ServiceName% is MISSING
:: The following directory is for .NET 4.0
@REM set DOTNETFX2=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319
@REM set PATH=%PATH%;%DOTNETFX2%
@REM :: If the service is mising => Install service => Run service
@REM echo Installing %ServiceName% in to Service.msc
@REM %DOTNETFX2%\InstallUtil.exe "%~dp0WindowsService.exe"
@REM sc start %ServiceName%


)
echo sssssssssssssssssssssssssssssss
pause 100000
pause
echo Done.


