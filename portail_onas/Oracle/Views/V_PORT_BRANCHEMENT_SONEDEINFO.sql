
  CREATE OR REPLACE FORCE EDITIONABLE VIEW "GMF_CRM"."V_PORT_BRANCHEMENT_SONEDEINFO" ("REFERENCE_SONEDE", "SPT_REFE_SONEDE", "PAR_REFE_SONEDE", "PAR_LNAME_SONEDE", "STREET_SONEDE", "ZIPCODE_SONEDE", "CODE_ARRONDISSEMENT", "EMAIL", "TEL") AS 
  select t.sag_refe_sonede REFERENCE_SONEDE,
       t.spt_refe_sonede ,
       t.par_refe_sonede ,
       t.par_lname_sonede ,
       t.street_sonede ,
       t.zipcode_sonede ,
       t.code_arrondissement ,
       PK_PRTUTILITY.GetContactByParId(t.par_id_onas,0) EMAIL ,
       PK_PRTUTILITY.GetContactByParId(t.par_id_onas,1) TEL
  from GMF_ONAS.REPL_PDL_TOURNEE t
;
