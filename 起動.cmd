@echo off
rem ブートクエスト Windows 編 を起動する。dist が無ければ発行してから起動する。
chcp 65001 >nul
pushd "%~dp0"
if not exist "dist\WinBootQuest.exe" (
  echo dist が無いので発行します...
  dotnet publish src\WinBootQuest.App -c Release -o dist -nologo -v:q || pause
)
start "" "dist\WinBootQuest.exe"
popd
