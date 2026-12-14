@echo off
chcp 65001 >nul
REM CRIMESIGHT Revival - puts the game's files back as they were (server address and credits line)
REM The game folder: CRIMESIGHT_DIR if it is set, otherwise Steam's default one
set "GAME=%CRIMESIGHT_DIR%"
if not defined CRIMESIGHT_DIR set "GAME=C:\Program Files (x86)\Steam\steamapps\common\CrimeSight"
python "%~dp0tools\patch_client.py" "%GAME%" --restore
python "%~dp0tools\credits_patch.py" "%GAME%" --restore
pause
