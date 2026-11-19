CREATE OR REPLACE PACKAGE BODY PK_PRTUSERPDL AS
PROCEDURE AddFromWeb
(
  p_pup_id out number,
  p_pus_id in number,
  p_sag_id in number,
  p_sag_refe_sonede in varchar2,
  p_par_refe in varchar2 default null
)
IS
BEGIN
  if(p_sag_id) is not null then
    select max(pup_id)
    into   p_pup_id
    from   prtuserpdl
    where  pus_id = p_pus_id
    and    sag_id = p_sag_id;

    if p_pup_id is not null then
      return;
    end if;

    select seq_prtuserpdl.nextval into p_pup_id from dual;
    insert into prtuserpdl(pup_id,
                           pus_id,
                           sag_id
                           )
                    values(p_pup_id,
                           p_pus_id,
                           p_sag_id
                           );
  elsif(p_sag_refe_sonede is not null) then
    select max(pup_id)
    into   p_pup_id
    from   prtuserpdl
    where  pus_id = p_pus_id
    and    sag_refe_sonede = p_sag_refe_sonede;

    if p_pup_id is not null then
      return;
    end if;

    select seq_prtuserpdl.nextval into p_pup_id from dual;
    insert into prtuserpdl(pup_id,
                           pus_id,
                           sag_refe_sonede
                           )
                    values(p_pup_id,
                           p_pus_id,
                           p_sag_refe_sonede
                           );
  elsif(p_par_refe is not null)then
     AddPdlsOnasFromWeb(p_pus_id,'ONAS',p_par_refe);
  end if;
  commit;
END;
---------------------------------------
PROCEDURE AddPdlsOnasFromWeb
(
  p_pus_id in number,
  p_type_piece in varchar2,
  p_num_piece in varchar2
)
IS
  cursor c1(parId number)
  is
    select psc.spt_id
    from   tecpresptcontact psc,
           v_port_pdl_onas pdl
    where  psc.par_id = parId
    and    psc.vow_precontacttp = 2890 --proprietaire
    and    psc.psc_enddt is null
    and    psc.spt_id = pdl.spt_id;

  v_pup_id number;
  v_par_id number;
  v_sag_id number;
BEGIN
  if(p_type_piece = 'ONAS') then
    select max(par_id)
    into   v_par_id
    from   genparty
    where  par_refe = trim(p_num_piece);
  else
    select max(par.par_id)
    into   v_par_id
    from   genparty par,
           genrefext rex,
           genrefextdft ref,
           genvocword vow
    where  par.par_id = rex.rex_idorig
    and    rex.ref_id = ref.ref_id
    and    ref.vow_soft = vow.vow_id
    and    vow.vow_code = p_type_piece
    and    rex.rex_value = p_num_piece;
  end if;
    
  for s1 in c1(v_par_id) loop
    begin
      select max(pup_id)
      into   v_pup_id
      from   prtuserpdl
      where  pus_id = p_pus_id
      and    spt_id = s1.spt_id;
      
      select max(sag_id)
      into   v_sag_id
      from   agrserviceagr sag
      where  sag.spt_id = s1.spt_id;

      if v_pup_id is null then

          select seq_prtuserpdl.nextval into v_pup_id from dual;
          insert into prtuserpdl(pup_id,
                                 pus_id,
                                 sag_id,
                                 spt_id
                                 )
                          values(v_pup_id,
                                 p_pus_id,
                                 v_sag_id,
                                 s1.spt_id
                                 );
      end if;
    exception when others then
      null;
    end;
  end loop
  commit;
END;
end PK_PRTUSERPDL;
