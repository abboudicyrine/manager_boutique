CREATE OR REPLACE VIEW V_PORT_POINTDECOMPTAGE AS
SELECT spt.spt_id id,
       pup.sag_id idContrat  ,
       spt.spt_refe reference,
       par.par_fname||' '||par.par_lname nameProp,
       adr.adr_shortName adresse,
       decode(heq.heq_enddt,null,'Compteur pos�','Compteur d�pos� ') etat,
       equ.equ_realnumber compteur,
       decode(heq.heq_enddt,null,'Pos� le '||to_char(trunc(heq.heq_startdt),'dd/mm/yyyy'),'D�pos� le '||to_char(trunc(heq.heq_enddt),'dd/mm/yyyy')) etatCpt,
       rou.rou_name tournee,
       spt.spt_routeorder ordre,
       '' diffReleve,
       '' dateProchReleve,
       lower(pus.pus_login) usr
FROM   agrserviceagr sag,
       tecservicepoint spt,
       tecpresptcontact spc,
       genparty par,
       v_genadress adr,
       techequipment heq,
       tecequipment equ,
       tecroute rou,
       prtuserpdl pup,
       prtuser pus
WHERE  spt.spt_id = spc.spt_id
AND    spc.psc_enddt is null
AND    spc.vow_precontacttp = 2890
AND    spc.par_id = par.par_id
AND    spt.adr_id = adr.adr_id
AND    spt.spt_id = heq.spt_id
AND    trunc(heq.heq_startdt) = (select trunc(max(heq2.heq_startdt))
                          from   techequipment heq2
                          where  heq2.spt_id = spt.spt_id)
AND    heq.equ_id = equ.equ_id
AND    spt.rou_id = rou.rou_id
and    sag.spt_id = spt.spt_id
and    pup.sag_id = sag.sag_id
and    pup.pus_id = pus.pus_id;
comment on table V_PORT_POINTDECOMPTAGE is 'Vue portail des point de comptages';
