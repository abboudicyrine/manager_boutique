CREATE OR REPLACE VIEW V_PORT_HISTOROLECLIENTS AS
SELECT pup.pup_id id,
       -1 idClient,
       lower(pus.pus_login) usr,
       to_char(spt.spt_id) idPdl,
       spt.spt_refe refPdl ,
       to_char(sag.sag_id) idContrat,
       sag.sag_refe contrat,
       adr.adr_shortName adressPdl,
       par.par_fname||' '||par.par_lname nameProp,
       0  prop,
       0 abonne,
       0 payeur,
       1 autres,
       '1' estPurementOnas
FROM   tecservicepoint spt,
       tecpresptcontact spc,
       genparty par,
       agrserviceagr sag,
       v_genadress adr,
       prtuserpdl pup,
       prtuser pus
where  spt.adr_id = adr.adr_id
and    spt.spt_id = sag.spt_id
AND    spt.spt_id = spc.spt_id
AND    trunc(spc.psc_startdt) = (select trunc(max(spc2.psc_startdt))
                                 from   tecpresptcontact spc2
                                 where  spc2.spt_id = spt.spt_id)
AND    spc.vow_precontacttp = 2890
AND    spc.par_id = par.par_id
and    pup.sag_id = sag.sag_id
and    pup.pus_id = pus.pus_id
and    pup.sag_refe_sonede is null
UNION ALL
SELECT pup.pup_id id,
       -1 idClient,
       lower(pus.pus_login) usr,
       'ONAS_SPT_'||spt.spt_id idPdl,
       spt.spt_refe refPdl ,
       'ONAS_SAG_'||spt.spt_id idContrat,
       spt.spt_refe contrat,
       adr.adr_shortName adressPdl,
       par.par_fname||' '||par.par_lname nameProp,
       0  prop,
       0 abonne,
       0 payeur,
       1 autres,
       '1' estPurementOnas
FROM   tecservicepoint spt,
       tecpresptcontact spc,
       genparty par,
       v_genadress adr,
       prtuserpdl pup,
       prtuser pus
where  spt.adr_id = adr.adr_id
AND    spt.spt_id = spc.spt_id
AND    trunc(spc.psc_startdt) = (select trunc(max(spc2.psc_startdt))
                                 from   tecpresptcontact spc2
                                 where  spc2.spt_id = spt.spt_id)
AND    spc.vow_precontacttp = 2890
AND    spc.par_id = par.par_id
and    pup.spt_id = spt.spt_id
and    pup.pus_id = pus.pus_id
and    pup.sag_refe_sonede is null
and    pup.sag_id is null
union all
SELECT pup.pup_id id,
       -1 idClient,
       lower(pus.pus_login) usr,
       'SND_SPT_'||sag.spt_refe_sonede idPdl,
       sag.spt_refe_sonede refPdl ,
       'SND_SAG_'||sag.sag_refe_sonede idContrat,
       sag.sag_refe_sonede contrat,
       sag.street_sonede || ' '|| sag.zipcode_sonede adressPdl,
       sag.par_lname_sonede nameProp,
       0  prop,
       0 abonne,
       0 payeur,
       1 autres,
       '0' estPurementOnas
FROM   repl_pdl_tournee sag,
       prtuserpdl pup,
       prtuser pus
where  pup.sag_refe_sonede = sag.sag_refe_sonede
and    pup.pus_id = pus.pus_id
and    pup.sag_id is null
and    pup.spt_id is null;
comment on table V_PORT_HISTOROLECLIENTS is 'Vue portail des roles des clients';
