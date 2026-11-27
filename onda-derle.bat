@echo off
cd /d "%~dp0"
dotnet build samples\Onda.Demo\Onda.Demo.csproj -c Debug -v minimal -clp:NoSummary > build.log 2>&1
if errorlevel 1 (echo DERLEME HATASI >> build.log) else (echo TAMAM >> build.log)
