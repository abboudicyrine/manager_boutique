  CREATE OR REPLACE VIEW V_PORT_CONTACT_REFSND 
  AS 
  select con.con_id id,
       -1 idClient,
       lower(pus.pus_login) usr,
       'SND_SPT_'||r.spt_refe_sonede idPdl,
       con.con_name type,
       dos.dos_refe numero,
       dos.dos_startdt datecreation,
       dos.dos_enddt datecloture,
       GETETAPENCOUR_FROM_DOS(dos.dos_id) etapeencours,
       null rendezvous,
       con.con_comment||' '||dos.dos_comment commentaire,
       dos.dos_status etat,
       '' objet,
       '' CONTRAT
from   wfcontact con,
       wfhprocess hpr,
       wfdossier dos,
       repl_pdl_tournee r,
       prtuserpdl pup,
       prtuser pus,
       wffolder f
where    con.con_id = hpr.con_id
and    f.wdo_id = hpr.wdo_id
and    hpr.dos_id = dos.dos_id
and    r.par_id_onas = f.par_id
and    pup.sag_refe_sonede = r.sag_refe_sonede
and    pup.pus_id = pus.pus_id
and    pup.spt_id is null
and    pup.sag_id is null
;
