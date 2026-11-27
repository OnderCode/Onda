@echo off
cd /d "%~dp0"
echo Onda demo yayina hazirlaniyor... > publish.log
if exist publish rmdir /s /q publish
dotnet publish samples\Onda.Demo\Onda.Demo.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish\demo >> publish.log 2>&1
if errorlevel 1 (echo YAYIN HATASI >> publish.log & exit /b 1)
start "" /wait "publish\demo\Onda.Demo.exe" --shots "%~dp0publish\shots"
copy /y "samples\Onda.Demo\BENIOKU.txt" "publish\demo\BENIOKU.txt" >nul
powershell -NoProfile -Command "Compress-Archive -Path 'publish\demo\*' -DestinationPath 'publish\Onda-Demo-v0.3.zip' -Force" >> publish.log 2>&1
echo TAMAM >> publish.log
