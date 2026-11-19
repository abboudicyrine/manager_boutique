CREATE OR REPLACE VIEW V_PORT_HISTOFACTURES AS
SELECT to_char(deb.deb_id) id,
       to_char(deb.par_id) idPayeur,
       lower(pus.pus_login) usr,
       to_char(deb.sag_id) idAbn,
       to_char(spt.spt_id) idPdl,
       deb.deb_refe reference,
       sag.sag_refe contrat,
       par.par_fname||' '||par.par_lname nameProp,
       '' train,
       extract(year from deb.deb_date) annee,
       0 periode,
       fact.cod_module codeType,
       fact.nom_module type,
       '' namePayeur,
       '' adressPai,
       bil.bil_calcdt dateCalc,
       deb.deb_date dateOff,
       deb.deb_duedt dateExig,
       bil.bil_amountht mntHT,
       bil.bil_amounttva mntTVA,
       bil.bil_amountttc mntTTC,
       to_char(bil.bil_id) bilid,
       0 mntRST,
       0 impayee
FROM   v_facture_onas fact,
       gendebt deb,
       genbill bil,
       agrserviceagr sag,
       genparty par,
       tecservicepoint spt,
       prtuserpdl pup,
       prtuser pus
WHERE  fact.bil_id = bil.bil_id
and    deb.deb_id = bil.deb_id
AND    deb.sag_id = sag.sag_id
AND    deb.par_id = par.par_id
AND    sag.spt_id = spt.spt_id
AND    bil.bil_cancel_id is null
AND    (deb.deb_amountinit - nvl(deb.deb_amount_cash,0))=0
and    sag.sag_id = pup.sag_id
and    pup.pus_id = pus.pus_id
and    pup.sag_refe_sonede is null
UNION ALL
SELECT to_char(deb.deb_id) id,
       to_char(deb.par_id) idPayeur,
       lower(pus.pus_login) usr,
       'ONAS_SAG_'||spt.spt_id idAbn,
       'ONAS_SPT_'||spt.spt_id idPdl,
       deb.deb_refe reference,
       spt.spt_refe contrat,
       par.par_fname||' '||par.par_lname nameProp,
       '' train,
       extract(year from deb.deb_date) annee,
       0 periode,
       fact.cod_module codeType,
       fact.nom_module type,
       '' namePayeur,
       '' adressPai,
       bil.bil_calcdt dateCalc,
       deb.deb_date dateOff,
       deb.deb_duedt dateExig,
       bil.bil_amountht mntHT,
       bil.bil_amounttva mntTVA,
       bil.bil_amountttc mntTTC,
       to_char(bil.bil_id) bilid,
       0 mntRST,
       0 impayee
FROM   v_facture_onas fact,
       genbillmodule blm,
       gendebt deb,
       genbill bil,
       genparty par,
       tecservicepoint spt,
       prtuserpdl pup,
       prtuser pus
WHERE  fact.bil_id = bil.bil_id
and    blm.bil_id = bil.bil_id
and    deb.deb_id = bil.deb_id
AND    deb.par_id = par.par_id
AND    blm.spt_id = spt.spt_id
AND    bil.bil_cancel_id is null
AND    (deb.deb_amountinit - nvl(deb.deb_amount_cash,0))=0
and    spt.spt_id = pup.spt_id
and    pup.pus_id = pus.pus_id
and    pup.sag_refe_sonede is null
and    pup.sag_id is null
union all
SELECT fac.deb_refe id,
       fac.deb_refe idPayeur,
       lower(pus.pus_login) usr,
       'SND_SAG_'||pdl.sag_refe_sonede idAbn,
       'SND_SPT_'||pdl.spt_refe_sonede idPdl,
       fac.deb_refe reference,
       pdl.sag_refe_sonede contrat,
       '' nameProp,
       fac.exercice||'-'||fac.periode train,
       fac.exercice annee,
       fac.periode periode,
       'FC' codeType,
       'Facture cycle' type,
       '' namePayeur,
       '' adressPai,
       fac.send_dte dateCalc,
       fac.send_dte dateOff,
       fac.send_dte dateExig,
       nvl(fac.BLI_MTTC_EAUNONCONVEN,0) mntHT,
       nvl(fac.NB_RESTANT,0) mntTVA,
       (nvl(fac.BLI_MTTC_SCHED_CAPITAL,0) + nvl(fac.BLI_MTTC_SCHED_CAPITAL,0)) mntTTC,
       fac.deb_refe bilid,
       nvl(fac.BLI_MTTC_TOTAL,0) mntRST,
       0 impayee
FROM   facture_onas fac,
       repl_pdl_tournee pdl,
       prtuserpdl pup,
       prtuser pus
WHERE  pdl.sag_refe_sonede = pup.sag_refe_sonede
and    pdl.spt_refe_sonede = fac.spt_refe
and    pup.pus_id = pus.pus_id
and    pup.spt_id is null
and    pup.sag_id is null
;

