CREATE OR REPLACE VIEW V_PORT_HISTOCONTACTSPDL AS
SELECT 'TEC'||psc.psc_id id,
       psc.spt_id idPdl,
       par.par_id idClient,
       par.par_fname||' '||par.par_lname name,
       vow.vow_name role,
       vow.vow_code code,
       'TEC'||vow.vow_code type,
       psc.psc_startdt dateDebut,
       psc.psc_enddt dateFin
FROM   tecpresptcontact psc,
       genvocword vow,
       genparty par
WHERE  psc.spt_id is not null
and    psc.vow_precontacttp = vow.vow_id
and    psc.par_id = par.par_id
union all
SELECT 'AGR'||cot.cot_id id,
       sag.spt_id idPdl,
       par.par_id idClient,
       par.par_fname||' '||par.par_lname name,
       vow.vow_name role,
       vow.vow_code code,
       'AGR'||vow.vow_code type,
       cot.cot_startdt dateDebut,
       cot.cot_enddt dateFin
FROM   agrcustagrcontact cot,
       agrserviceagr sag,
       genvocword vow,
       genparty par
WHERE  cot.sag_id is not null
AND    cot.sag_id = sag.sag_id
AND    cot.vow_agrcontacttp = vow.vow_id
AND    cot.par_id = par.par_id;
