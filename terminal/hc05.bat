@echo off
rem Commande hc05 : terminal serie pour module Bluetooth HC-05
rem   hc05            -> choix du port puis mode interactif
rem   hc05 COM5       -> mode interactif sur COM5
rem   hc05 COM5 "ON"  -> envoi unique
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0hc05.ps1" %*