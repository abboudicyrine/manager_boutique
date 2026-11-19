
  CREATE OR REPLACE FORCE EDITIONABLE VIEW "GMF_CRM"."V_PORT_NOTIFICATION" ("IDCLIENT", "USR", "MESSAGE", "DTE", "DEMANDE", "DOC", "LU") AS 
  select
idClient,
usr,
message,
dte,
demande,
doc,
lu
from
(select * from v_port_notification_devis
union
select * from v_port_notification_fact
)
;

