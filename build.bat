@echo off
setlocal

set CSC=C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe
if not exist "%CSC%" (
    echo .NET Framework 3.5 compiler not found.
    exit /b 1
)

set OUT=bin\Release
if not exist "%OUT%" mkdir "%OUT%"

"%CSC%" /nologo /target:winexe /out:"%OUT%\ArcadeCabinetUI.exe" ^
  /reference:System.dll ^
  /reference:System.Core.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Windows.Forms.dll ^
  /reference:System.Xml.dll ^
  Program.cs ^
  AppApplicationContext.cs ^
  AttractModeForm.cs ^
  CabinetBrowseForm.cs ^
  Controls\ArcadeGameListControl.cs ^
  MainForm.cs ^
  SettingsForm.cs ^
  KeyboardSettingsForm.cs ^
  ArtworkDisplayForm.cs ^
  Models\InputAction.cs ^
  Settings\KeyboardBindings.cs ^
  Models\RecommendedGames.cs ^
  Models\BrowseListMode.cs ^
  Models\GameInfo.cs ^
  Models\ArtworkType.cs ^
  Models\MonitorAssignment.cs ^
  Settings\AppSettings.cs ^
  Services\GameCacheService.cs ^
  Services\GameListService.cs ^
  Services\ArtworkService.cs ^
  Services\MameLauncher.cs ^
  Services\ArtworkMonitorManager.cs ^
  Services\DisplayResolutionService.cs ^
  Services\AppController.cs ^
  Properties\AssemblyInfo.cs

if errorlevel 1 (
    echo Build failed.
    exit /b 1
)

echo Built %OUT%\ArcadeCabinetUI.exe
endlocal
