@echo off
rem Lance le jeu via Steam avec le profil Jarvis. Un lancement normal depuis Steam reste sans mod.
start "" "C:\Program Files (x86)\Steam\steam.exe" -applaunch 1366540 --doorstop-enable true --doorstop-target "%APPDATA%\r2modmanPlus-local\DysonSphereProgram\profiles\Jarvis\BepInEx\core\BepInEx.Preloader.dll"
rem Commande vocale locale : se ferme toute seule avec le jeu.
start "" "%~dp0..\Programme\JarvisVoix.exe"
