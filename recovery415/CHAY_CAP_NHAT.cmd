@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
if not exist "BEO_Update_415.exe" goto incomplete
if not exist "BEO_415.zip" goto incomplete
start "" "%~dp0BEO_Update_415.exe" --zip "%~dp0BEO_415.zip" --restart
exit /b 0
:incomplete
echo Hay giai nen toan bo goi cuu ho ra thu muc rieng truoc khi chay.
pause
exit /b 1
