  CREATE OR REPLACE FORCE EDITIONABLE VIEW "GMF_CRM"."V_PORT_NOTIFICATION_FACT" ("IDCLIENT", "USR", "MESSAGE", "DTE", "DEMANDE", "DOC", "LU") AS 
  select -1 idClient,
       usr usr,
       REF_FACTURE message,
       DTE_FACTURE dte,
       LIB_FACTURE demande,
       'DOSSIER N?: ' || NUM_DOS || ' / DEVIS N?:' || NUM_DEVIS doc,
       ltrim(TO_CHAR(MNT_FACTURE, '999999999990d999')) lu
  from (select g.bil_code REF_FACTURE,
               g.bil_credt DTE_FACTURE,
               'FACTURE' LIB_FACTURE,
               c.numero NUM_DOS,
               g.bil_amountttc MNT_FACTURE,
               q.quo_ref NUM_DEVIS,
               c.usr usr
          from worquotation   q,
               v_port_contact c,
               wfhprocess     p,
               genbill        g,
               worbill        w
         where q.wdo_id = p.wdo_id
           and c.numero = p.dos_id
           and g.bil_id = w.bil_id
           and g.bil_id = w.bil_id
           and w.doc_type = 0
           and w.doc_id = q.quo_id)

;
