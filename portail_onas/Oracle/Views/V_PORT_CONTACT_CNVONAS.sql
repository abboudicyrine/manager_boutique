  CREATE OR REPLACE VIEW V_PORT_CONTACT_CNVONAS
  AS 
  select con.con_id id,
       -1 idClient,
       lower(pus.pus_login) usr,
       to_char(sag.spt_id) idPdl,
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
       agrserviceagr sag,
       AGRCUSTOMERAGR c,
       prtuserpdl pup,
       prtuser pus,
       wffolder f
where  con.con_mcon_id is not null
and    con.con_id = hpr.con_id
and    f.wdo_id = hpr.wdo_id
and    hpr.dos_id = dos.dos_id
and    c.par_id = f.par_id
and    c.cag_id = sag.cag_id
and    pup.sag_id = sag.sag_id
and    pup.pus_id = pus.pus_id
and    pup.sag_refe_sonede is null

;
