CREATE OR REPLACE VIEW V_PORT_COMPTES AS
SELECT aco.aco_id id,
       aco.par_id idClient,
       sco.sag_id idAbn,
       sag.sag_refe refAbn,
       0 solde
FROM   genaccount aco,
       agrsagaco sco,
       agrserviceagr sag
WHERE  aco.aco_id = sco.aco_id
and    sco.sag_id = sag.sag_id
and    sco.sco_startdt = (select max(sco2.sco_startdt)
                          from   agrsagaco sco2
                          where  sco2.sag_id = sag.sag_id);
