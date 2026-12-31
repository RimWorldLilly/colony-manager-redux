@echo off
setlocal EnableExtensions

cd /d "%~dp0" || exit /b 1
set "REPO_ROOT=%CD%"
for %%I in ("%REPO_ROOT%\..") do set "DEPENDENCY_ROOT=%%~fI"
set "WORKSHOP_REFS=%REPO_ROOT%\.deps\refs"
set "SOLUTION=%REPO_ROOT%\ColonyManagerRedux.sln"

echo.
echo === Colony Manager Redux - RimWorld 1.7 Release build ===
echo.

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [ERROR] .NET SDK 10 is required, but dotnet was not found on PATH.
    goto :Failed
)

set "HAS_NET10="
for /f "tokens=1" %%S in ('dotnet --list-sdks 2^>nul ^| findstr /r "^10\."') do set "HAS_NET10=1"
if not defined HAS_NET10 (
    echo [ERROR] .NET SDK 10 is required. Install the .NET 10 SDK and run Build.bat again.
    goto :Failed
)

call :RequireFile "%SOLUTION%" || goto :Failed
call :RequireFile "%REPO_ROOT%\Directory.Build.props" || goto :Failed
call :RequireFile "%REPO_ROOT%\Directory.Build.targets" || goto :Failed
call :RequireFile "%DEPENDENCY_ROOT%\rimworld-utils\Common.props" || goto :Failed
call :RequireFile "%DEPENDENCY_ROOT%\rimworld-utils\Common.targets" || goto :Failed
call :RequireFile "%DEPENDENCY_ROOT%\ilyvion.Laboratory\Source\ilyvion.Laboratory\ilyvion.Laboratory.csproj" || goto :Failed
call :RequireFile "%DEPENDENCY_ROOT%\RealisticOrbitalTrade\Source\RealisticOrbitalTrade\RealisticOrbitalTrade.csproj" || goto :Failed
call :RequireFile "%REPO_ROOT%\Lilly-Framework\Assemblies\Lilly.Framework.dll" || goto :Failed

call :RequireFile "%WORKSHOP_REFS%\2009463077\1.7\Assemblies\HarmonyMod.dll" || goto :Failed
call :RequireFile "%WORKSHOP_REFS%\2830943477\AnimalGenetics.dll" || goto :Failed
call :RequireFile "%WORKSHOP_REFS%\2894401734\1.7\Assemblies\EndlessGrowth.dll" || goto :Failed
call :RequireFile "%WORKSHOP_REFS%\3264193512\1.7\Assemblies\AAAA.dll" || goto :Failed
call :RequireFile "%WORKSHOP_REFS%\3520130671\1.7\Assemblies\NiceBillTab.dll" || goto :Failed
call :RequireFile "%WORKSHOP_REFS%\3525414162\1.7\Assemblies\TD_Enhancement_Pack.dll" || goto :Failed

echo [BUILD] Restoring NuGet packages and compiling the Release solution.
dotnet build "%SOLUTION%" --configuration Release --nologo ^
    "-p:RimWorldVersion=1.7" ^
    "-p:ProjectDependenciesBasePath=%DEPENDENCY_ROOT%" ^
    "-p:RimWorldSteamWorkshopFolderPath=%WORKSHOP_REFS%"
if errorlevel 1 goto :BuildFailed

call :RequireFile "%REPO_ROOT%\1.7\Assemblies\ColonyManagerRedux.dll" || goto :Failed
call :RequireFile "%REPO_ROOT%\1.7\Assemblies\ColonyManagerRedux.Managers.dll" || goto :Failed
call :RequireFile "%REPO_ROOT%\Integrations\AAAA\1.7\Assemblies\ColonyManagerRedux.AAAA.dll" || goto :Failed
call :RequireFile "%REPO_ROOT%\Integrations\AnimalGenetics\1.7\Assemblies\ColonyManagerRedux.AnimalGenetics.dll" || goto :Failed
call :RequireFile "%REPO_ROOT%\Integrations\EndlessGrowth\1.7\Assemblies\ColonyManagerRedux.EndlessGrowth.dll" || goto :Failed
call :RequireFile "%REPO_ROOT%\Integrations\NiceBillTab\1.7\Assemblies\ColonyManagerRedux.NiceBillTab.dll" || goto :Failed
call :RequireFile "%REPO_ROOT%\Integrations\RealisticOrbitalTrade\1.7\Assemblies\ColonyManagerRedux.RealisticOrbitalTrade.dll" || goto :Failed
call :RequireFile "%REPO_ROOT%\Integrations\TDEnhancementPack\1.7\Assemblies\ColonyManagerRedux.TDEnhancementPack.dll" || goto :Failed

echo.
echo [SUCCESS] All RimWorld 1.7 Release assemblies were created.
echo Core:         1.7\Assemblies
echo Integrations: Integrations\*\1.7\Assemblies
echo BridgeTools:  1.7\BridgeTools
echo.
exit /b 0

:RequireFile
if not exist "%~1" (
    echo [ERROR] Required file is missing: "%~1"
    exit /b 1
)
exit /b 0

:BuildFailed
echo.
echo [ERROR] The Release build failed. No output DLLs were committed.
exit /b 1

:Failed
echo.
echo [ERROR] Build prerequisites are incomplete. See the missing file or SDK above.
exit /b 1
