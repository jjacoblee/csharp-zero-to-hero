@echo off
rem Windows entry point: course test 07   (wraps scripts\course.ps1, no execution-policy change needed)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\course.ps1" %*
exit /b %ERRORLEVEL%
