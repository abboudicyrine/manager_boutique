 CREATE OR REPLACE FORCE EDITIONABLE VIEW "GMF_CRM"."V_PORT_NOTIFICATION_DEVIS" ("IDCLIENT", "USR", "MESSAGE", "DTE", "DEMANDE", "DOC", "LU") AS 
  select
-1 idClient,
usr usr,
REF_DEVIS message,
DTE_DEVIS dte,
LIB_DEVIS demande,
'N? '||NUM_DOS||': '||NOM_DOS doc,
ltrim(TO_CHAR(MNT_DEVIS, '999999999990d999')) lu
from
(select q.quo_ref REF_DEVIS,
       case
         when nvl(q.QUO_PARENT_ID, 0) > 0 then
          'DEVIS SURVEILLANCE'
         ELSE
          'DEVIS TRAVAUX'
       end LIB_DEVIS,
       q.quo_ttcamount MNT_DEVIS,
       c.numero NUM_DOS,
       q.quo_credt DTE_DEVIS,
       c.type NOM_DOS,
       c.usr usr
  from worquotation q, v_port_contact c, wfhprocess p
 where q.wdo_id = p.wdo_id
   and c.numero = p.dos_id)

;

