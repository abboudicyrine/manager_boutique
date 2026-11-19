@echo off
set fich=E:\sauvegarde_fichier\Sauv_sic\archivelog
set jour=7
forfiles -p %fich% -s -m * /D -%jour% -c "cmd /c del @FILE"
@exit