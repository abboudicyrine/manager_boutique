CREATE OR REPLACE VIEW V_PORT_SMT_LIGNEFACTURE AS
SELECT ite.ite_code CODELIGNE,
       bli.bil_id,
       fact.deb_id,
       ite.ite_name NOMLIGNE,
       ite.ite_name_a NOMLIGNE_A,
       bli.BLI_VOLUMEFACT QTE,
       bli.bli_mht MHT,
       bli.BLI_PUHT PUHT,
       bli.BLI_MTTVA MTVA,
       bli.bli_mttc MTTC,
       tva.tva_name,
       bli.bli_number numero,
       fact.deb_footer,
       fact.sag_refe,
       fact.par_refe
  FROM genbilline bli, 
       V_PORT_SMT_FACTURES fact,
       genitem ite,
       gentva tva
 WHERE fact.bil_id = bli.bil_id
 and   bli.ite_id = ite.ite_id
 and   bli.tva_id = tva.tva_id
union
select 'PBRCH' CODELIGNE,
       bil.bil_id,
       fact.deb_id,
       'Facilite branchement' NOMLIGNE,
       'Facilite branchement' NOMLIGNE_A,
       1 QTE,
       (pbd.PBD_CRHT+pbd.PBD_ITRMHT) MHT,
       (pbd.PBD_CRHT+pbd.PBD_ITRMHT) PUHT,
       (pbd.PBD_CRTVA+pbd.PBD_ITRMTVA) MTVA,
       (pbd.PBD_CRHT+pbd.PBD_ITRMHT+pbd.PBD_CRTVA+pbd.PBD_ITRMTVA) mttc,
       '' tva_name,
       99999 numero,
       fact.deb_footer,
       fact.sag_refe,
       fact.par_refe
  from gendebt deb, 
       genbill bil, 
       V_PORT_SMT_FACTURES fact,
       genpayschedbrdetail pbd
 where deb.deb_id = bil.deb_id
   and bil.bil_id = fact.bil_id
   and deb.pbd_id = pbd.pbd_id;
