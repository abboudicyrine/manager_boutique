CREATE OR REPLACE VIEW V_PORT_IMPAYEES AS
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
       to_char(bil.bil_cancel_id) bilcancelid,
       (deb.deb_amountinit - nvl(deb.deb_amount_cash,0)) mntRST,
       1 impayee
FROM   v_facture_onas fact,
       gendebt deb,
       genbill bil,
       agrserviceagr sag,
       genparty par,
       tecservicepoint spt,
       prtuserpdl pup,
       prtuser pus
WHERE  fact.bil_id = bil.bil_id
and    bil.deb_id  = deb.deb_id
AND    deb.sag_id = sag.sag_id
AND    deb.par_id = par.par_id
AND    sag.spt_id = spt.spt_id
AND    bil.bil_cancel_id is null
AND    (deb.deb_amountinit - nvl(deb.deb_amount_cash,0))>0
and    sag.sag_id = pup.sag_id
and    pup.pus_id = pus.pus_id
and    pup.sag_refe_sonede is null;
