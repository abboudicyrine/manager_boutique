CREATE OR REPLACE VIEW V_PORT_ABONNEMENT AS
SELECT sag.sag_id id,
       sag.spt_id idPdl,
       sag.sag_refe reference,
       0 soldeAbn,
       '' nameAbonne,
       '' namePayeur,
       sag.sag_startdt dateDebut,
       sag.sag_enddt dateFin,
       grf.grf_name groupFact,
       ofr.ofr_name offreType,
       agp.agp_nextfactdtold dateDerFact,
       agp.agp_nextfactdt dateProchFact,
       agp.agp_nextreaddt dateProchRel,
       '' modPaie,
       '' etapRelance,
       lower(pus.pus_login) usr
FROM   agrserviceagr sag,
       agrcustagrcontact cot,
       agrcustagrcontact cot2,
       agrpayor pay,
       agrgrpfact grf,
       agrhsagofr hsf,
       agroffer ofr,
       agrplanningagr agp,
       prtuserpdl pup,
       prtuser pus
WHERE  sag.sag_id = cot.sag_id
and    sag.sag_id = cot2.sag_id
and    cot.vow_agrcontacttp = 2574
and    cot2.cot_id = pay.cot_id
and    sag.grf_id = grf.grf_id
and    sag.sag_id = hsf.sag_id
and    hsf.hsf_startdt = (select max(hsf2.hsf_startdt)
                          from   agrhsagofr hsf2
                          where  hsf2.sag_id = sag.sag_id)
and    hsf.ofr_id = ofr.ofr_id
AND    sag.sag_id = agp.sag_id
AND    pup.sag_id = sag.sag_id
and    pup.pus_id = pus.pus_id;
comment on table V_PORT_ABONNEMENT is 'Vue portail des abonnements';
