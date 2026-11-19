  CREATE OR REPLACE FORCE EDITIONABLE VIEW "GMF_CRM"."V_PORT_CONTACT" ("ID", "IDCLIENT", "USR", "IDPDL", "TYPE", "NUMERO", "DATECREATION", "DATECLOTURE", "ETAPEENCOURS", "RENDEZVOUS", "COMMENTAIRE", "ETAT", "OBJET", "CONTRAT") AS 
  select id,
       idclient,
       usr,
       idpdl,
       type,
       numero,
       datecreation,
       datecloture,
       etapeencours,
       rendezvous,
       commentaire,
       etat,
       objet,
       contrat
  from (select *
          from V_PORT_CONTACT_refsnd
        union
        select *
          from V_PORT_CONTACT_cnvonas
        union
        select *
          from V_PORT_CONTACT_BRONAS)
;
