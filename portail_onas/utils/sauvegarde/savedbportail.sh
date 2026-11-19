#####################################################################################
# PROCEDURE DE SAUVEGARDE DES DONNEES DU PORTAIL      	CREATED : 06-07-2021   		    #
#                                          	MODIFIED:                #
#                                          	BY : Hamdi Amine ELKHALDI                   #
#                                           STE : ARAB SOFT  		    #
#  SAUVEGARDE JOURNALIERE		                                            #
#                                                                                   #
#####################################################################################

DAT=`date +%d%m%Y%HH%M`
echo "--------------------------------------------------------------------------"  >>  SAUVEPORTAIL-HIST.LOG
echo "DEBUT  SAUVEGARDE PORTAIL DB Le `date` :"  >>  SAUVEPORTAIL-HIST.LOG
USERNAME="sauv_sic"      
PASSWORD="FtpSon@185S1c*"
SERVER="172.16.0.185"
#repertoire distant du serveur ftp
BACKUPDIR="/Sauv_sic/portail"
export DirName=TMP-EXPORT
export FileName=PORTAIL-DB-$DAT
rm -rf $DirName*
echo "   DEBUT  EXPORT DB Le `date` :"  >>  SAUVEPORTAIL-HIST.LOG
mongodump --host=172.16.41.5 --port=27017 --db=ng2_portail --username=agentportail --password=Portail2020+. --out=$DirName --gzip
echo "   FIN    EXPORT DB Le `date`"  >>  SAUVEPORTAIL-HIST.LOG
echo "   DEBUT COMPRESSION FICHIER LE `date ` :" >> SAUVEPORTAIL-HIST.LOG 
tar -zcvf $FileName.tar.gz $DirName
rm -rf $DirName*
echo "   FIN   COMPRESSION FICHIER LE `date `" >> SAUVEPORTAIL-HIST.LOG 
echo "   DEB TRSF FICHIER  `date `:" >> SAUVEPORTAIL-HIST.LOG 
FILEDAT="$FileName.tar.gz"
lftp -e "cd ${BACKUPDIR};   mput  -E ${FILEDAT}* ; bye" -u $USERNAME,$PASSWORD $SERVER
echo "     FIN TRSF FICHIER  `date ` ">> SAUVEPORTAIL-HIST.LOG 
echo "FIN  SAUVEGARDE PORTAIL DB Le `date` :"  >>  SAUVEPORTAIL-HIST.LOG
echo "--------------------------------------------------------------------------"  >>  SAUVEPORTAIL-HIST.LOG
echo "   "  >>  SAUVEPORTAIL-HIST.LOG