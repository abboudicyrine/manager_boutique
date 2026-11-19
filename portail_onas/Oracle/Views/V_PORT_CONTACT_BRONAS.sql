  CREATE OR REPLACE VIEW V_PORT_CONTACT_BRONAS
  AS 
  select con.con_id id,
       -1 idClient,
       lower(pus.pus_login) usr,
       'ONAS_SPT_'||c.spt_id  idPdl,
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
       tecpresptcontact c,
       prtuserpdl pup,
       prtuser pus,
       wffolder f
where  con.con_id = hpr.con_id
and    f.wdo_id = hpr.wdo_id
and    hpr.dos_id = dos.dos_id
and    c.par_id = f.par_id
and    pup.spt_id = c.spt_id
and    pup.pus_id = pus.pus_id
and    pup.sag_refe_sonede is null
and    pup.sag_id is null
and    not exists(select 1 from repl_pdl_tournee t where t.spt_id_onas = pup.spt_id)
;

