CREATE OR REPLACE VIEW V_PORT_ABONNEMENT_PDL AS
SELECT to_char(sag.sag_id) idAbn,
       to_char(sag.spt_id) idPdl,
       sag.sag_refe referenceAbn,
       0 soldeAbn,
       par1.par_fname||' '||par1.par_lname nameAbonne,
       par1.par_fname||' '||par1.par_lname namePayeur,
       sag.sag_startdt dateDebut,
       sag.sag_enddt dateFin,
       '' groupFact,
       '' offreType,
       '' dateDerFact,
       '' dateProchFact,
       '' dateProchRel,
       '' modPaie,
       '' etapRelance,
       spt.spt_refe referencePdl,
       par.par_fname||' '||par.par_lname nameProp,
       adr.adr_shortName adressePdl,
       '' etatCpt,
       '' compteur,
       '' etatCptLe,
       '' tournee,
       '' ordre,
       '' diffReleve,
       '' dateProchReleve,
       lower(pus.pus_login) usr
FROM   agrserviceagr sag,
       agrcustagrcontact cot,
       agrcustagrcontact cot2,
       genparty par1,
       genparty par2,
       agrpayor pay,
       prtuserpdl pup,
       prtuser pus,
       tecservicepoint spt,
       tecpresptcontact spc,
       genparty par,
       v_genadress adr
WHERE  sag.sag_id = cot.sag_id
and    sag.sag_id = cot2.sag_id
and    cot.vow_agrcontacttp = 2574
and    cot2.cot_id = pay.cot_id
and    cot.par_id = par1.par_id
and    cot2.par_id = par2.par_id
AND    spt.spt_id = spc.spt_id
AND    trunc(spc.psc_startdt) = (select trunc(max(spc2.psc_startdt))
                                 from   tecpresptcontact spc2
                                 where  spc2.spt_id = spt.spt_id)
AND    spc.vow_precontacttp = 2890
AND    spc.par_id = par.par_id
AND    spt.adr_id = adr.adr_id
and    sag.spt_id = spt.spt_id
and    pup.sag_id = sag.sag_id
and    pup.pus_id = pus.pus_id
and    pup.sag_refe_sonede is null
union all
SELECT 'ONAS_SAG_'||spt.spt_id idAbn,
       'ONAS_SPT_'||spt.spt_id idPdl,
       spt.spt_refe referenceAbn,
       0 soldeAbn,
       par.par_fname||' '||par.par_lname nameAbonne,
       par.par_fname||' '||par.par_lname namePayeur,
       spc.psc_startdt dateDebut,
       null dateFin,
       '' groupFact,
       '' offreType,
       '' dateDerFact,
       '' dateProchFact,
       '' dateProchRel,
       '' modPaie,
       '' etapRelance,
       spt.spt_refe referencePdl,
       par.par_fname||' '||par.par_lname nameProp,
       adr.adr_shortName adressePdl,
       '' etatCpt,
       '' compteur,
       '' etatCptLe,
       '' tournee,
       '' ordre,
       '' diffReleve,
       '' dateProchReleve,
       lower(pus.pus_login) usr
FROM   prtuserpdl pup,
       prtuser pus,
       tecservicepoint spt,
       tecpresptcontact spc,
       genparty par,
       v_genadress adr
WHERE  spt.spt_id = spc.spt_id
AND    trunc(spc.psc_startdt) = (select trunc(max(spc2.psc_startdt))
                                 from   tecpresptcontact spc2
                                 where  spc2.spt_id = spt.spt_id)
AND    spc.vow_precontacttp = 2890
AND    spc.par_id = par.par_id
AND    spt.adr_id = adr.adr_id
and    pup.spt_id = spt.spt_id
and    pup.pus_id = pus.pus_id
and    pup.sag_refe_sonede is null
and    pup.sag_id is null
union all
SELECT 'SND_SAG_'||sag.sag_refe_sonede idAbn,
       'SND_SPT_'||sag.spt_refe_sonede idPdl,
       sag.sag_refe_sonede referenceAbn,
       0 soldeAbn,
       par_lname_sonede nameAbonne,
       par_lname_sonede namePayeur,
       sag.sag_startdt_sonede dateDebut,
       sag.sag_enddt_sonede dateFin,
       '' groupFact,
       '' offreType,
       '' dateDerFact,
       '' dateProchFact,
       '' dateProchRel,
       '' modPaie,
       '' etapRelance,
       sag.spt_refe_sonede referencePdl,
       par_lname_sonede nameProp,
       sag.street_sonede || ' '|| sag.zipcode_sonede adressePdl,
       '' etatCpt,
       '' compteur,
       '' etatCptLe,
       '' tournee,
       '' ordre,
       '' diffReleve,
       '' dateProchReleve,
       lower(pus.pus_login) usr
FROM   repl_pdl_tournee sag,
       prtuserpdl pup,
       prtuser pus
WHERE  pup.sag_refe_sonede = sag.sag_refe_sonede
and    pup.pus_id = pus.pus_id
and    pup.sag_id is null;

