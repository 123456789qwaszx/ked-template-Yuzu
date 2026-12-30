@echo off
setlocal
cd /d "%~dp0"
if not defined UNITY_EDITOR set "UNITY_EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.3.16f1\Editor\Unity.exe"
if not exist "%UNITY_EDITOR%" (
    echo Install Unity 6000.3.16f1 or set UNITY_EDITOR to the path of Unity.exe.
    pause
    exit /b 1
)
for %%R in (ked-command-executor ked-progression-runtime UIPresentationFlow ked-presentation-runtime) do (
    if not exist "..\%%R\Assets" (
        echo Missing %%R. Run bash scripts/setup-local-packages.sh in Git Bash first.
        pause
        exit /b 1
    )
)
start "" "%UNITY_EDITOR%" -projectPath "%CD%" -executeMethod YuzuArtwork.Open
