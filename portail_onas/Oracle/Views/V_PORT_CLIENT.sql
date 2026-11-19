CREATE OR REPLACE VIEW V_PORT_CLIENT AS
SELECT par.par_id id,
       par.par_refe reference,
       'passwd'  mdp ,
       0 solde,
       par.par_fname||' '||par.par_lname name,
       '-' adress,
       vow.vow_name type,
       par.par_telp telPers,
       par.par_telw telPro,
       par.par_telm telMob,
       par.par_telf fax,
       '' web,
       par.par_email mail
FROM   genparty par,
       genvocword vow
WHERE  par.par_status = 1
and    par.par_id in(55055)
and    par.vow_typsag = vow.vow_id ;
comment on table V_PORT_CLIENT is 'Vue portail des clients';
