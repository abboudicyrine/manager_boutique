CREATE OR REPLACE PACKAGE BODY PK_PRTUTILITY AS
  FUNCTION Prop(
    p_par_id genparty.par_id %type,
    p_spt_id tecservicepoint.spt_id %type)
  RETURN varchar2
  IS
    v_date date;
  BEGIN
    select spc.psc_enddt
    into   v_date
    from   tecpresptcontact spc,
           genvocword vow
    where  spc.par_id = p_par_id
    and    spc.spt_id = p_spt_id
    and    spc.vow_precontacttp = vow.vow_id
    and    vow.vow_code = '1'
    and    rownum = 1;

    if v_date is null then
      return 1;
    else
      return 0;
    end if;
  EXCEPTIOn WHEN no_data_found
    then
      return -1;
  END Prop;
  ------------------------------------------------------------------
  FUNCTION Abn(
    p_par_id genparty.par_id %type,
    p_spt_id tecservicepoint.spt_id %type)
  RETURN varchar2
  IS
    v_date date;
  BEGIN
    select cot.cot_enddt
    into   v_date
    from   agrcustagrcontact cot,
           agrserviceagr sag,
           genvocword vow
    where  cot.par_id = p_par_id
    and    cot.sag_id = sag.sag_id
    and    sag.spt_id = p_spt_id
    and    cot.vow_agrcontacttp = vow.vow_id
    and    vow.vow_code = '2'
    and    rownum = 1;

    if v_date is null then
      return 1;
    else
      return 0;
    end if;
  EXCEPTIOn WHEN no_data_found
    then
      return -1;
  END Abn;
  ------------------------------------------------------------------
  FUNCTION Pay(
    p_par_id genparty.par_id %type,
    p_spt_id tecservicepoint.spt_id %type)
  RETURN varchar2
  IS
    v_date date;
  BEGIN
    select cot.cot_enddt
    into   v_date
    from   agrcustagrcontact cot,
           agrserviceagr sag,
           agrpayor pay
    where  cot.par_id = p_par_id
    and    cot.sag_id = sag.sag_id
    and    sag.spt_id = p_spt_id
    and    cot.cot_id = pay.cot_id
    and    rownum = 1;

    if v_date is null then
      return 1;
    else
      return 0;
    end if;
  EXCEPTIOn WHEN no_data_found
    then
      return -1;
  END Pay;
  -----------------------------------------------------------
  FUNCTION Autre(
    p_par_id genparty.par_id %type,
    p_spt_id tecservicepoint.spt_id %type)
  RETURN varchar2
  IS
    v_date date;
  BEGIN
    BEGIN
      select cot.cot_enddt
      into   v_date
      from   agrcustagrcontact cot,
             agrserviceagr sag,
             genvocword vow
      where  cot.par_id = p_par_id
      and    cot.sag_id = sag.sag_id
      and    sag.spt_id = p_spt_id
      and    cot.vow_agrcontacttp = vow.vow_id
      and    vow.vow_code not in('2','PAY')
      and    rownum = 1;

      if v_date is null then
        return 1;
      else
        return 0;
      end if;
    EXCEPTIOn WHEN no_data_found
      then
        null;
    END;

    BEGIN
      select spc.psc_enddt
    into   v_date
    from   tecpresptcontact spc,
           genvocword vow
    where  spc.par_id = p_par_id
    and    spc.spt_id = p_spt_id
    and    spc.vow_precontacttp != vow.vow_id
    and    vow.vow_code = '1'
    and    rownum = 1;

      if v_date is null then
        return 1;
      else
        return 0;
      end if;
    EXCEPTIOn WHEN no_data_found
      then
        null;
    END;

    return -1;
  END Autre;
  --------------------------------------------------------------------
END pk_prtutility;
