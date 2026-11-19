@echo off
set fich=E:\sauvegarde_fichier\Sauv_sic\portail
set jour=15
forfiles -p %fich% -s -m *.tar.gz /D -%jour% -c "cmd /c del @FILE"
@exit