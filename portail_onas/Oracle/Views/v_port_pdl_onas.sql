create or replace view v_port_pdl_onas
as
select spt.* 
from tecservicepoint spt
where not exists (select 1 from repl_pdl_tournee t where t.spt_id_onas = spt.spt_id);

comment on table v_port_pdl_onas is 'Vue pour les PDL purement ONAS';
