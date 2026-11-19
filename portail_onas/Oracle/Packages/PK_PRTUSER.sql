create or replace PACKAGE PK_PRTUSER AS
PROCEDURE AddFromWeb
(
  p_pus_id out number,
  p_pus_reference in varchar2,
  p_pus_login in varchar2,
  p_pus_password in varchar2,
  p_pus_fname in varchar2,
  p_pus_lname in varchar2,
  p_pus_adress in varchar2,
  p_pus_tel in varchar2,
  p_pus_status in number
);
end PK_PRTUSER;

