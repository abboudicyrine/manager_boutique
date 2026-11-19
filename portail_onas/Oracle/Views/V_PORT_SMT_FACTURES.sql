CREATE OR REPLACE VIEW V_PORT_SMT_FACTURES AS
SELECT deb.deb_id,
       deb.par_id,
       bil.bil_id,
       deb.deb_refe,
       deb.deb_footer,
       sag.sag_refe,
       par.par_refe,
       par.par_lname,
       par.par_fname,
       (trunc(deb.deb_date)- 90) date_debut,
       trunc(deb.deb_date) date_fin,
       deb.deb_duedt,
       (bil.bil_amountht + nvl(pbd.PBD_CRHT,0) + nvl(pbd.PBD_ITRMHT,0)) mntHT,
       (bil.bil_amounttva + nvl(pbd.PBD_CRTVA,0) + nvl(pbd.PBD_ITRMTVA,0)) mntTVA,
       (bil.bil_amountttc + nvl(pbd.PBD_CRHT,0) + nvl(pbd.PBD_ITRMHT,0) + nvl(pbd.PBD_CRTVA,0) + nvl(pbd.PBD_ITRMTVA,0)) mntTTC,
       (deb.deb_amountinit + nvl(pbd.pbd_amountremain,0) - nvl(deb.deb_amount_cash,0)) mntRST,
       decode((deb.deb_amountinit + nvl(pbd.pbd_amountremain,0) - nvl(deb.deb_amount_cash,0)),0,'Paid','Available') impayee
FROM   gendebt deb,
       genpayschedbrdetail pbd,
       genbill bil,
       agrbill agr,
       agrserviceagr sag,
       genparty par
WHERE  deb.deb_id = bil.deb_id
and    deb.pbd_id = pbd.pbd_id(+)
AND    bil.bil_id = agr.bil_id
AND    agr.sag_id = sag.sag_id
AND    bil.bil_cancel_id is null
and    deb.deb_withshed = 0
AND    (deb.deb_amountinit - nvl(deb.deb_amount_cash,0))>0
and    deb.par_id = par.par_id
and    agr.vow_agrbilltype in (2563,2566,2567) 
;

comment on table V_PORT_SMT_FACTURES is 'Vue des factures pour interfaçage SMT';
