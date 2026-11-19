CREATE OR REPLACE VIEW V_PORT_LIGNEFACTURE AS
SELECT ite.ite_code CODELIGNE,
       bli.bil_id,
       ite.ite_name NOMLIGNE,
       ite.ite_name_a NOMLIGNE_A,
       bli.BLI_VOLUMEFACT QTE,
       bli.bli_mht MHT,
       bli.BLI_PUHT PUHT,
       bli.BLI_MTTVA MTVA,
       bli.bli_mttc MTTC,
       bli.bli_number numero
  FROM genbilline bli, 
       genitem ite
 WHERE bli.ite_id = ite.ite_id;
