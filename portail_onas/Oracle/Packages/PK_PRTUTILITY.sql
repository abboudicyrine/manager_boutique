create or replace PACKAGE PK_PRTUTILITY AS

  FUNCTION Prop(
    p_par_id genparty.par_id %type,
    p_spt_id tecservicepoint.spt_id %type)
       RETURN varchar2;
  FUNCTION Abn(
    p_par_id genparty.par_id %type,
    p_spt_id tecservicepoint.spt_id %type)
       RETURN varchar2;
  FUNCTION Pay(
    p_par_id genparty.par_id %type,
    p_spt_id tecservicepoint.spt_id %type)
       RETURN varchar2;
  FUNCTION Autre(
    p_par_id genparty.par_id %type,
    p_spt_id tecservicepoint.spt_id %type)
       RETURN varchar2;
end pk_prtutility;
