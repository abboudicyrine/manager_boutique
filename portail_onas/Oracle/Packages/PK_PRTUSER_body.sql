CREATE OR REPLACE PACKAGE BODY PK_PRTUSER AS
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
)
IS
BEGIN
  select max(pus_id)
  into   p_pus_id
  from   prtuser
  where  lower(pus_login) = lower(p_pus_login);

  if p_pus_id is not null then
    return;
  end if;

  select seq_prtuser.nextval into p_pus_id from dual;
  insert into prtuser(pus_id,
                      pus_reference,
                      pus_login,
                      pus_password,
                      pus_fname,
                      pus_lname,
                      pus_adress,
                      pus_tel,
                      pus_status)
               values(p_pus_id,
                      p_pus_reference,
                      p_pus_login,
                      p_pus_password,
                      p_pus_fname,
                      p_pus_lname,
                      p_pus_adress,
                      p_pus_tel,
                      p_pus_status
                      );
 commit;
END;
end PK_PRTUSER;

