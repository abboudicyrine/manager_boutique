CREATE OR REPLACE VIEW V_PORT_EXISTS_ABONNEMENT AS
SELECT 'SND_SAG_'||sag.sag_refe_sonede sag_id,
       'SND_SPT_'||sag.spt_refe_sonede spt_id,
       sag.sag_refe_sonede sag_refe,
       '0' type_onas 
FROM   repl_pdl_tournee sag
UNION ALL
SELECT 'ONAS_PAR_'||par.par_id sag_id,
       'ONAS_PAR_'||par.par_id spt_id,
       par.par_refe sag_refe,
       '1' type_onas 
FROM   genparty par
where  exists (select 1 
               from   tecpresptcontact psc,
                      v_port_pdl_onas spt
               where  psc.par_id = par.par_id
               and    psc.vow_precontacttp = 2890
               and    psc.spt_id = spt.spt_id
               )
;

comment on table V_PORT_EXISTS_ABONNEMENT is 'Vue pour vérifier si le numéro du contrat saisie est valide';


