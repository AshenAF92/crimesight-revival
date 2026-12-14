@echo off
chcp 65001 >nul
REM CRIMESIGHT Revival - local server for testing (logs every message)
title CRIMESIGHT Revival - server
cd /d "%~dp0server"
python server.py --debug
pause
