  CREATE OR REPLACE FORCE EDITIONABLE VIEW "GMF_CRM"."V_PORT_CONTACT_OLD" ("ID", "IDCLIENT", "USR", "IDPDL", "TYPE", "NUMERO", "DATECREATION", "DATECLOTURE", "ETAPEENCOURS", "RENDEZVOUS", "COMMENTAIRE", "ETAT", "OBJET", "CONTRAT") AS 
  select con.con_id id,
       -1 idClient,
       lower(pus.pus_login) usr,
       sag.spt_id idPdl,
       con.con_name type,
       dos.dos_refe numero,
       dos.dos_startdt datecreation,
       dos.dos_enddt datecloture,
       '' etapeencours,
       null rendezvous,
       con.con_comment||' '||dos.dos_comment commentaire,
       dos.dos_status etat,
       '' objet,
       '' CONTRAT
from   wfcontact con,
       wfhprocess hpr,
       wfdossier dos,
       wflistobject lob,
       agrserviceagr sag,
       prtuserpdl pup,
       prtuser pus
where  con.con_mcon_id is not null
and    con.con_id = hpr.con_id
and    hpr.dos_id = dos.dos_id
and    con.lob_id = lob.lob_id
and    lob.vow_object = 3048
and    lob.lob_idext = sag.spt_id
and    pup.sag_id = sag.sag_id
and    pup.pus_id = pus.pus_id
and    pup.sag_refe_sonede is null
and    EXTRACT(YEAR FROM dos.dos_startdt) in (EXTRACT(YEAR FROM sysdate)-1, EXTRACT(YEAR FROM sysdate))
;
