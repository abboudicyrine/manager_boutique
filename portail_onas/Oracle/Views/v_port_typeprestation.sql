create or replace view v_port_typeprestation as
select distinct con.con_id id, con.con_refe codeTypPrt, con.con_name libTypPrt
from   wfcontact con,
       wfcondos cod,
       genvocword vow
where  con.con_mcon_id is null
and    con.vow_oridmd = vow.vow_id
and    vow.vow_code = 'WEB'
and    con.con_id = cod.con_id;
