#####################################################################################
# PROCEDURE DE SAUVEGARDE DES DONNEES          	CREATED : 21.11.2019   		    #
#                                          	MODIFIED: 30.12.2019                #
#                                          	BY : KILANI AYARI                   #
#                                                   STE : ARAB SOFT  		    #
#  SAUVEGARDE JOURNALIERE		                                            #
#                                                                                   #
#####################################################################################

i=$1
if [ $i = "m" ]
 then TEMP="matin/"
 else
  if [ $i = "s" ]
   then TEMP="soir/"
   else TEMP="/"
  fi 
fi
TMP=/tmp; export TMP
TMPDIR=$TMP; export TMPDIR
ORACLE_HOSTNAME=SRV-SICORACLE; export ORACLE_HOSTNAME
ORACLE_UNQNAME=DB12C; export ORACLE_UNQNAME
ORACLE_BASE=/oracle/data; export ORACLE_BASE
ORACLE_HOME=/oracle/oracle; export ORACLE_HOME
ORACLE_SID=DB12C; export ORACLE_SID
ORACLE_TERM=xterm; export ORACLE_TERM 
PATH=$PATH:$ORACLE_HOME/bin:/usr/sbin:/usr/ccs/bin:/etc:. ; export PATH
LD_LIBRARY_PATH=$ORACLE_HOME/lib:/lib:/usr/lib; export LD_LIBRARY_PATH
LD_LIBRARY_PATH=$ORACLE_HOME/lib:/lib:/usr/lib; export LD_LIBRARY_PATH 
CLASSPATH=$ORACLE_HOME/JRE:$ORACLE_HOME/jlib:$ORACLE_HOME/rdbms/jlib; export CLASSPATH 
export NLS_LANG=AMERICAN_AMERICA.AR8MSWIN1256
export LANG=en_us.utf-8
cd /orasauve/sauve/
DAT=`date +%w`

echo "DEB  SAUVEGARDE $TEMP Le `date` :"  >>  SAUVE-HIST.LOG
# fichiers de sauvegarde 
#parametre serveur ftp
#  utilisateur et password serveur distant FTP
USERNAME="sauv_sic"      
PASSWORD="FtpSon@185S1c*"
SERVER="172.16.0.185"
#repertoire distant du serveur ftp
BACKUPDIR="/Sauv_sic/$DAT/$TEMP"

#: savesic

export MonFile=SAUVE-SIC-$DAT
rm -rf $MonFile* 
echo "  DEB EXPORT SIC_SONEDE:  `date `" >> SAUVE-HIST.LOG 
expdp system/********* schemas=SIC_SONEDE,IGSA,AQUSER_SND directory=EXPORT dumpfile=$MonFile.dmp logfile=$MonFile.log 
echo "     FIN EXPORT SIC_SONEDE:  `date `" >> SAUVE-HIST.LOG 
echo "     DEB ZIP SAUVE_SIC  :  `date ` " >> SAUVE-HIST.LOG 
#gzip -v -f $MonFile* 
echo "     FIN ZIP SAUVE_SIC  :  `date ` " >> SAUVE-HIST.LOG 
# TRANSFERT DES FICHEIR VERS LE SERVEUR DE SAUVEGARDE 
echo "     DEB TRSF SAUVE_SIC :  `date `" >> SAUVE-HIST.LOG 
FILEDAT="/orasauve/sauve/$MonFile"
#commande ftp de transfert des fichiers
lftp -e "cd ${BACKUPDIR};   mput  -E ${FILEDAT}* ; bye" -u $USERNAME,$PASSWORD $SERVER
echo "     FIN TRSF SAUVE_SIC :  `date ` ">> SAUVE-HIST.LOG 

#goto quitter
#goto savearch

#savearch:
#export MonFile=SAUVE-ARCH-$DAT
#rm -rf $MonFile* 
#echo "  DEB EXPORT SIC_ARCH:  `date `" >> SAUVE-HIST.LOG 
#expdp system/******* schemas=SIC_ARCH directory=EXPORT dumpfile=$MonFile.dmp logfile=$MonFile.log 
#echo "     FIN EXPORT SIC_ARCH  :  `date ` ">> SAUVE-HIST.LOG 
#echo "     DEB ZIP   :  `date ` ">> SAUVE-HIST.LOG 
#gzip -v -f $MonFile* 
#echo "     FIN ZIP SAUVE_ARCH :  `date `" >> SAUVE-HIST.LOG 
## TRANSFERT DES FICHEIR VERS LE SERVEUR DE SAUVEGARDE 
#echo "     DEB TRSF SAUVE_ARCH :  `date `" >> SAUVE-HIST.LOG 
#FILEDAT="/orasauve/sauve/$MonFile"
##commande ftp de transfert des fichiers
#lftp -e "cd ${BACKUPDIR};   mput  -E ${FILEDAT}* ; bye" -u $USERNAME,$PASSWORD $SERVER
#echo "     FIN TRSF SAUVE_ARCH:  `date `" >> SAUVE-HIST.LOG 
#
##goto quitter
##goto savework
#
##quitter:
echo "FIN  SAUVEGARDE $TEMP Le `date` :"  >>  SAUVE-HIST.LOG
