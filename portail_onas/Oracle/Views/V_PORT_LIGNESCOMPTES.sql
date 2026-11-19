CREATE OR REPLACE VIEW V_PORT_LIGNESCOMPTES AS
SELECT v.aco_id idCompte,
       v.par_id idClient,
       v.deb_id idFacture,
       v.oper_date dateOpr,
       v.deb_refe reference,
       v.agrbilltype type,
       v.amountdebit debit,
       v.amountcredit credit,
       null cumul
FROM   v_compte_client v;
