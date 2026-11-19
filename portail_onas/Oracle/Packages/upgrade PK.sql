--Ajouter/Modifier Procedure dans PK_WFCONTACT
Procedure CreateConDosWdoFromMCon
  (
    p_con_id      in wfcontact.con_refe %type,
    p_sag_id        in agrserviceagr.sag_id%type,
    p_par_id        in genparty.par_id %type,
    p_spt_id        in tecservicepoint.spt_id%type,
    p_ageconnection in genagent.age_id%type,
    p_dos_id        out wfdossier.dos_id %type,
    p_wdo_id        out wffolder.wdo_id %type,
    p_msg           out varchar2
  ) IS
    v_con_id      WFCONTACT.con_id %type;
    v_con_name    WFCONTACT.con_name %type;
    v_con_mcon_id WFCONTACT.con_mcon_id %type;
    v_con_inout   WFCONTACT.con_inout %type;
    v_cls_id      WFCONTACT.cls_id %type;
    v_org_id      WFCONTACT.org_id %type;
    v_cpg_id      WFCONTACT.cpg_id %type;
    v_vow_oridmd  WFCONTACT.vow_oridmd %type;
    v_vow_urgenc  WFCONTACT.vow_urgenc %type;
    v_vow_centre  WFCONTACT.vow_centre %type;
    v_con_comment WFCONTACT.con_comment %type;
  begin
    select con_id,
           con_name,
           con_inout,
           cls_id,
           org_id,
           cpg_id,
           vow_oridmd,
           vow_urgenc,
           vow_centre,
           con_comment
    into   v_con_mcon_id,
           v_con_name,
           v_con_inout,
           v_cls_id,
           v_org_id,
           v_cpg_id,
           v_vow_oridmd,
           v_vow_urgenc,
           v_vow_centre,
           v_con_comment
    from   wfcontact
    where  con_id = p_con_id;

    ApplyAllModel(v_con_id
                 ,v_con_name
                 ,v_con_mcon_id
                 ,v_con_inout
                 ,v_cls_id
                 ,null
                 ,null
                 ,null
                 ,v_org_id
                 ,v_cpg_id
                 ,v_vow_oridmd
                 ,v_vow_urgenc
                 ,v_vow_centre
                 ,v_con_comment
                 ,sysdate
                 ,null
                 ,p_ageconnection
                 ,p_sag_id
                 ,p_par_id
                 ,p_spt_id
                 ,p_dos_id
                 ,p_wdo_id
                 ,p_msg);
  Exception
    when no_data_found then
      p_msg := 'Mod?le de contact non trouvé';
  end CreateConDosWdoFromMCon;
----------------

--Modifier les ligne de code suivnate dans PK_WFSTP.Wffolder_Instance

--recuperation des info client
--hkh 25/05/2021 : ajouter begin exception pour gérer le cas ou le p_par_id is null (no data found)
begin
  select par.par_lname,par.par_fname,par.adr_id into v_par_lname, v_par_fname, v_adr_id
  from genparty par 
  where par.par_id = p_par_id;
  
  update wfdossier ds set ds.WTA_AFF_ID = v_wta_current,
  ds.PAR_AFF_ID = p_par_id,
  ds.ADR_AFF_ID = v_adr_id,
  ds.PAR_AFF_NAME = v_par_lname||' '||v_par_fname,
  ds.WTA_AFF_NAME = v_wta_nom
  where ds.dos_id = p_dos_id;
exception when others then
  null;
end;

--end modif ech
-------------------------

-- Modifier les lignes de code dans PK_WFCONTACT
      PK_WFSTEP.Wffolder_Instance(p_msg
                               ,p_wdo_id
                               ,v_wmd_id
                               ,p_dos_id
                               ,p_ageconnection
                               ,p_par_id);
------------------

