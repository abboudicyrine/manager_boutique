create or replace PACKAGE PK_PRTUSERPDL AS
PROCEDURE AddFromWeb
(
  p_pup_id out number,
  p_pus_id in number,
  p_sag_id in number,
  p_sag_refe_sonede in varchar2,
  p_par_refe in varchar2 default null
);
PROCEDURE AddPdlsOnasFromWeb
(
  p_pus_id in number,
  p_type_piece in varchar2,
  p_num_piece in varchar2
);
end PK_PRTUSERPDL;

