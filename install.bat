@echo off
rem Installe hc05 et hc05-pilote (voir install.ps1 pour les options)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1" %*
pause
