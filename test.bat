@echo off
setlocal

set CSC=C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe
if not exist "%CSC%" (
    echo .NET Framework 3.5 compiler not found.
    exit /b 1
)

set ROOT=%~dp0
set OUT=%ROOT%bin\Test
set NUNIT_FRAMEWORK=%ROOT%packages\NUnit.2.6.4\lib\nunit.framework.dll
set NUNIT_CONSOLE=%ROOT%packages\NUnit.Runners.2.6.4\tools\nunit-console.exe

if not exist "%NUNIT_FRAMEWORK%" (
    echo NUnit not found. Run:
    echo   powershell -Command "Invoke-WebRequest -Uri https://www.nuget.org/api/v2/package/NUnit/2.6.4 -OutFile packages\NUnit.2.6.4.nupkg; Copy-Item packages\NUnit.2.6.4.nupkg packages\NUnit.2.6.4.zip; Expand-Archive packages\NUnit.2.6.4.zip packages\NUnit.2.6.4 -Force"
    echo   powershell -Command "Invoke-WebRequest -Uri https://www.nuget.org/api/v2/package/NUnit.Runners/2.6.4 -OutFile packages\NUnit.Runners.2.6.4.nupkg; Copy-Item packages\NUnit.Runners.2.6.4.nupkg packages\NUnit.Runners.2.6.4.zip; Expand-Archive packages\NUnit.Runners.2.6.4.zip packages\NUnit.Runners.2.6.4 -Force"
    exit /b 1
)

if not exist "%OUT%" mkdir "%OUT%"

echo Building ArcadeCabinetUI.dll...
"%CSC%" /nologo /target:library /out:"%OUT%\ArcadeCabinetUI.dll" ^
  /reference:System.dll ^
  /reference:System.Core.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Windows.Forms.dll ^
  /reference:System.Xml.dll ^
  "%ROOT%Program.cs" ^
  "%ROOT%AppApplicationContext.cs" ^
  "%ROOT%AttractModeForm.cs" ^
  "%ROOT%CabinetBrowseForm.cs" ^
  "%ROOT%Controls\ArcadeGameListControl.cs" ^
  "%ROOT%MainForm.cs" ^
  "%ROOT%SettingsForm.cs" ^
  "%ROOT%KeyboardSettingsForm.cs" ^
  "%ROOT%ArtworkDisplayForm.cs" ^
  "%ROOT%Models\InputAction.cs" ^
  "%ROOT%Settings\KeyboardBindings.cs" ^
  "%ROOT%Models\RecommendedGames.cs" ^
  "%ROOT%Models\BrowseListMode.cs" ^
  "%ROOT%Models\GameInfo.cs" ^
  "%ROOT%Models\ArtworkType.cs" ^
  "%ROOT%Models\MonitorAssignment.cs" ^
  "%ROOT%Settings\AppSettings.cs" ^
  "%ROOT%Services\GameCacheService.cs" ^
  "%ROOT%Services\GameListService.cs" ^
  "%ROOT%Services\ArtworkService.cs" ^
  "%ROOT%Services\MameLauncher.cs" ^
  "%ROOT%Services\ArtworkMonitorManager.cs" ^
  "%ROOT%Services\DisplayResolutionService.cs" ^
  "%ROOT%Services\AppController.cs" ^
  "%ROOT%Properties\AssemblyInfo.cs"
if errorlevel 1 goto :failed

echo Building FakeMame.exe...
"%CSC%" /nologo /target:exe /out:"%OUT%\FakeMame.exe" /main:ArcadeCabinetUI.Tests.Fixtures.FakeMame ^
  "%ROOT%Tests\Fixtures\FakeMame.cs"
if errorlevel 1 goto :failed

echo Building ArcadeCabinetUI.Tests.dll...
"%CSC%" /nologo /target:library /out:"%OUT%\ArcadeCabinetUI.Tests.dll" ^
  /reference:System.dll ^
  /reference:System.Core.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Windows.Forms.dll ^
  /reference:System.Xml.dll ^
  /reference:"%OUT%\ArcadeCabinetUI.dll" ^
  /reference:"%NUNIT_FRAMEWORK%" ^
  "%ROOT%Tests\GameInfoTests.cs" ^
  "%ROOT%Tests\GameCacheServiceTests.cs" ^
  "%ROOT%Tests\ArtworkServiceTests.cs" ^
  "%ROOT%Tests\KeyboardBindingsTests.cs" ^
  "%ROOT%Tests\AppSettingsTests.cs" ^
  "%ROOT%Tests\GameListServiceTests.cs" ^
  "%ROOT%Tests\ArcadeGameListControlTests.cs" ^
  "%ROOT%Tests\Properties\AssemblyInfo.cs"
if errorlevel 1 goto :failed

copy /Y "%NUNIT_FRAMEWORK%" "%OUT%\nunit.framework.dll" >nul

echo Running tests...
pushd "%OUT%"
"%NUNIT_CONSOLE%" /nologo /framework:net-3.5 ArcadeCabinetUI.Tests.dll
set TEST_RESULT=%ERRORLEVEL%
popd

if not "%TEST_RESULT%"=="0" goto :failed

echo All tests passed.
endlocal
exit /b 0

:failed
echo Tests failed.
endlocal
exit /b 1
