@echo off
cd /d "%~dp0"
echo Onda derleniyor... > build.log
dotnet build samples\Onda.Demo\Onda.Demo.csproj -c Debug -v minimal >> build.log 2>&1
if errorlevel 1 (
  echo DERLEME HATASI >> build.log
  notepad build.log
  exit /b 1
)
echo TAMAM >> build.log
start "" "samples\Onda.Demo\bin\Debug\net10.0-windows\Onda.Demo.exe"
