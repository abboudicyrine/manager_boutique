create or replace view v_port_utilisateur as
select pus.pus_id,
       pus.pus_reference,
       lower(pus.pus_login) pus_login,
       pus.pus_password,
       pus.pus_fname,
       pus.pus_lname,
       pus.pus_adress,
       pus.pus_tel,
       pus.pus_status
from   prtuser pus;
