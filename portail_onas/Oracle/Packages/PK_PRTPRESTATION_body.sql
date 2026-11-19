CREATE OR REPLACE PACKAGE BODY PK_PRTPRESTATION AS
  PROCEDURE ValidationIndex(p_message     OUT VARCHAR2,
                            p_indexReleve IN number,
                            p_spt_id IN number) IS

    v_mcd_wheel tecmtrcfgdetail.mcd_wheel %type;

  BEGIN
     if (p_indexReleve < 0) then
      p_message := 'La valeur de l''index doit être positive.';
      return;
     end if;

    BEGIN
      SELECT c.mcd_wheel
        INTO v_mcd_wheel
        FROM tecmeter a, tecmtrcfg b, tecmtrcfgdetail c
       WHERE a.mtc_id = b.mtc_id
         AND b.mtc_id = c.mtc_id
         AND a.equ_id = pk_techequipment.GetCurrentMeterBySptId(p_spt_id, null, sysdate);
    EXCEPTION
      WHEN others THEN
        p_message := 'Il n''existe pas un compteur.';
    END;

    IF (length(p_indexReleve) > v_mcd_wheel) THEN
      p_message := 'L''index dépasse le nombre des roues.';
    END IF;

  EXCEPTION
    WHEN others THEN
      p_message := 'L''index doit être de type entier.';
  END ValidationIndex;

  PROCEDURE CalculConsommation(p_message    OUT VARCHAR2,
                               p_consommation OUT number,
                               p_equ_id     OUT number,
                               p_spt_id     IN number,
                               p_new_index  IN number,
                               p_mrd_previous_id IN number,
                               p_cpt_tour   IN VARCHAR2)
  IS

    v_meu_id      tecmtrcfgdetail.meu_id %type;
    v_mcd_num     tecmtrcfgdetail.mcd_num%type;
    v_mrd_id_prec tecmtrread.mrd_id%type;
    v_mrd_dt_prec tecmtrread.mrd_dt%type;
    v_mrd_dt      tecmtrread.mrd_dt%type := sysdate;

  BEGIN

    -- Récuperation de la configuration compteur
    SELECT tecmtr.meu_id, tech.equ_id, tecmtr.mcd_num
      INTO v_meu_id, p_equ_id, v_mcd_num
      FROM techequipment tech, tecmeter tecm, tecmtrcfgdetail tecmtr
     WHERE tech.heq_id = (SELECT max(heq_id) FROM techequipment WHERE spt_id = p_spt_id)
       AND tech.equ_id = tecm.equ_id
       AND tecmtr.mtc_id = tecm.mtc_id;

    -- Calcul consommation
    IF (p_cpt_tour = '1' or p_cpt_tour = 'true') THEN
      Pk_Tecmtrmeasure.Calcul_Consommation(p_consommation,
                                           v_mrd_dt_prec,
                                           v_mrd_id_prec,
                                           p_spt_id,
                                           p_equ_id,
                                           to_date(v_mrd_dt,
                                                   'dd/MM/yyyy HH24:MI:SS'),
                                           v_meu_id,
                                           v_mcd_num,
                                           p_new_index,
                                           p_mrd_previous_id,
                                           0,
                                           null,
                                           0,
                                           1);
    ELSE
      Pk_Tecmtrmeasure.Calcul_Consommation(p_consommation,
                                           v_mrd_dt_prec,
                                           v_mrd_id_prec,
                                           p_spt_id,
                                           p_equ_id,
                                           to_date(v_mrd_dt,
                                                   'dd/MM/yyyy HH24:MI:SS'),
                                           v_meu_id,
                                           v_mcd_num,
                                           p_new_index,
                                           p_mrd_previous_id,
                                           0,
                                           null,
                                           null,
                                           1);
    END IF;
    IF (p_consommation is null) THEN
      p_message := 'Une erreur est survenue lors du calcul de la consommation.';
    END IF;
  EXCEPTION
    WHEN others THEN
      p_message := 'Une erreur est survenue lors du calcul de la consommation.';
  END CalculConsommation;

  PROCEDURE GetLastMrd(p_message     OUT VARCHAR2,
                       p_mrd_previous_id OUT number,
                       p_mme_value OUT number,
                       p_spt_id IN number)
  IS

  BEGIN
    p_mrd_previous_id := PK_TECMTRREAD.GetLastMrdBySptForTsp(p_spt_id);

    select max(mme.mme_value)
    into   p_mme_value
    from   tecmtrmeasure mme
    where  mme.mrd_id = p_mrd_previous_id
    and    mme.mme_num = 1;
  EXCEPTION when others then
    p_message := 'Erreur lors de la récupération des information de la relève précédente';
  END GetLastMrd;

  PROCEDURE CreationReleveTemporaire(p_message OUT VARCHAR2,
                                     p_mrd_id OUT number,
                                     p_spt_id IN number,
                                     p_equ_id IN number,
                                     p_mme_value IN number,
                                     p_mme_consum IN number)
  IS
    v_mtc_id         tecmtrread.mtc_id %type;
    v_vow_readorg    tecmtrread.vow_readorig %type;
    v_vow_readreason tecmtrread.vow_readreason %type;
    v_vow_readmeth   tecmtrread.vow_readmeth %type;
    v_releve_dt      tecmtrread.mrd_dt %type;
    v_com_lib        tecmtrread.MRD_COMMENT %type;
    v_mme_id         tecmtrmeasure.mme_id %type;

    -- Details meter
    CURSOR getDetailTecmRead IS
      SELECT meu_id, mcd_num FROM tecmtrcfgdetail WHERE mtc_id = v_mtc_id;

  BEGIN
    v_com_lib := 'Relève pour estimation de facture depuis le WEB';

    -- Date de la relève
    v_releve_dt := sysdate;
    -- Origine de la relève
    v_vow_readorg := pk_genvocword.GetIdByCode('VOW_READORIG',
                                               'PRESTATION', --Prestation
                                               null);
    -- Motif de la relève
    v_vow_readreason := pk_genvocword.GetIdByCode('VOW_READREASON',
                                                  '2', --Intervention
                                                  null);
    -- Méthode de la relève
    v_vow_readmeth := pk_genvocword.GetIdByCode('VOW_READMETH', '1', null); --Manuelle

    -- Récupérer l'id du compteur
    SELECT tecm.mtc_id
      INTO v_mtc_id
      FROM tecequipment tecq, tecmeter tecm
     WHERE tecm.equ_id = p_equ_id
       AND tecq.equ_id = tecm.equ_id;

    IF v_mtc_id IS NOT null THEN
      PK_TECMTRREAD.Add(p_mrd_id,
                        p_spt_id,
                        p_equ_id,
                        v_mtc_id,
                        v_releve_dt,
                        null,
                        null,
                        v_vow_readorg,
                        v_vow_readmeth,
                        v_vow_readreason,
                        v_com_lib,
                        0,
                        null,
                        0,
                        0,
                        0,
                        0,
                        null,
                        null,
                        1,
                        1,
                        1,
                        null,
                        1);
    END IF;
    --Insertion details
    FOR listmrd IN getDetailTecmRead LOOP
      PK_TECMTRMEASURE.Add(v_mme_id,
                           p_mrd_id,
                           p_spt_id,
                           v_releve_dt,
                           listmrd.mcd_num,
                           p_mme_value,
                           p_mme_consum,
                           0,
                           0,
                           0,
                           null,
                           1,
                           listmrd.meu_id,
                           p_equ_id);
      exit;
    END LOOP;
  EXCEPTION
    WHEN no_data_found THEN
      p_message := 'Aucune donnée trouvée.';
    WHEN others THEN
      p_message := 'Une erreur est survenue lors de l''insertion de la relève.';
  END CreationReleveTemporaire;

  PROCEDURE SimulationFacturation(p_message OUT VARCHAR2,
                                  p_montant OUT number,
                                  p_consommation OUT number,
                                  p_spt_id IN number,
                                  p_sag_id IN number,
                                  p_cpt_tour IN varchar2,
                                  p_new_index IN number,
                                  p_mrd_previous_id IN number
                                  )
    IS
    p_cno_id           GENCTRANOMALY.cno_id %type;
    p_val_id           EXEVALUE.val_id %type;
    p_bil_id           AGRBILL.bil_id %type;
    p_bil_amountHT     GENBILL.bil_amountHT %type;
    p_bil_amountTVA    GENBILL.bil_amountTVA %type;
    p_bil_amountTTC    GENBILL.bil_amountTTC %type;
    p_wst_id           GENWORKSTATE.wst_id %type;
    v_mrd_dt date;
    v_vow_modefact  number;
    v_agp_sagdt date;
    v_mrd_id number;
    v_equ_id number;
   begin
    ValidationIndex(p_message,
                    p_new_index,
                    p_spt_id);
    if p_message is not null then
      return;
    end if;
    CalculConsommation(p_message,
                       p_consommation,
                       v_equ_id,
                       p_spt_id,
                       p_new_index,
                       p_mrd_previous_id,
                       p_cpt_tour);
    if p_message is not null then
      return;
    end if;
    --Creation de la relève temporaire pour la simulation
    CreationReleveTemporaire(p_message, v_mrd_id, p_spt_id, v_equ_id, p_new_index, p_consommation);
    if p_message is not null then
      return;
    end if;
    --Recuperation du type de facturation prévue et de Date abonnement
    select vow_modefactnext, to_date(agp_sagdt, 'dd/MM/yyyy')
    into   v_vow_modefact, v_agp_sagdt
    from   AGRPLANNINGAGR
    where  sag_id = p_sag_id;
    select mrd_dt
    into   v_mrd_dt
    from   tecmtrread
    where  mrd_id = v_mrd_id;

     -- traitement spécifique pour facturer que la relève objet de redressement
    update tecmtrread
    set    mrd_etatfact = 0,
           mrd_locked   = 1
    where  mrd_etatfact = 1
    and    mrd_id <> v_mrd_id
    and    spt_id  = p_spt_id;

    pk_agrbill.SimulateBill
    (
      p_cno_id          ,
      p_val_id          ,
      p_bil_id          ,
      p_bil_amountHT    ,
      p_bil_amountTVA   ,
      p_bil_amountTTC   ,
      p_wst_id          ,
      p_sag_id          => p_sag_id,
      p_ageconnection   => 0,
      p_factureEntrant  => 0,
      p_vow_modefact    => v_vow_modefact,
      p_agp_sagdt       => v_mrd_dt,
      p_vow_agrbilltype => 2568,
      p_run_id          => Null,
      p_redressement    => 0
    );

    p_montant := p_bil_amountTTC;

    -- traitement spécifique pour facturer que la relève objet de redressement
    update tecmtrread
    set    mrd_etatfact = 1,
          mrd_locked   = 0
    where  mrd_etatfact = 0
    and    mrd_locked   = 1
    and    mrd_id <> v_mrd_id
    and    spt_id  = p_spt_id;

    -- Remove Mrd
    delete from tecreaditebill where mrd_id = v_mrd_id;
    delete from genhctrl where mrd_id = v_mrd_id;
    delete from tecmtrmeasure where mrd_id = v_mrd_id;
    delete from tecmtrread  where mrd_id = v_mrd_id;
    commit;
  EXCEPTION when others then
     p_message := 'Une erreur est survenue lors du calcul de la facture';
     rollback;
     --v_mess := SQLERRM||DBMS_UTILITY.FORMAT_ERROR_BACKTRACE;
  END SimulationFacturation;
  
  Procedure CreateReclamation
  (
    p_reclam_id     in varchar,
    p_mcon_id       in wfcontact.con_refe %type,
    p_sag_id        in agrserviceagr.sag_id%type,
    p_spt_id        in tecservicepoint.spt_id%type,
    p_comment       in varchar2,
    p_con_id        out wfcontact.con_id %type,
    p_msg           out varchar2
  ) IS
     v_dos_id number;
     v_wdo_id number;
     v_par_id number;
     v_vow_centre_id number;
     v_vow_oridmd_id number;
     v_dos_refe varchar2(400);
     v_org_id number;
  begin
    --verifier si le pdl contient un dossier en cours avec le meme type
    select max(dos.dos_refe)
    into   v_dos_refe
    from   wfdossier dos,
           wfhprocess hpr,
           wfcontact con,
           wflistobject lob,
           genvocword vow
    where  con.con_mcon_id = p_mcon_id
    and    con.con_id = hpr.con_id
    and    hpr.dos_id = dos.dos_id
    and    dos.lob_id = lob.lob_id
    and    lob.vow_object = vow.vow_id
    and    vow.vow_code = '0'
    and    lob.lob_idext = p_spt_id
    and    dos.dos_status = 1;
    
    if v_dos_refe is not null then
       p_msg := 'Erreur : Il existe un dossier du meme type : Reference dossier = '||v_dos_refe;
       return;
    end if;
    --------------------------
    
    --Recuperation du client tutilaire du contrat
    select max(cag.par_id)
    into   v_par_id
    from   agrserviceagr sag,
           agrcustomeragr cag
    where  sag.sag_id = p_sag_id
    and    sag.cag_id = cag.cag_id;
    
    if v_par_id is null then
       p_msg := 'Erreur : Le contrat n''a pas de tutilaire';
       return;
    end if;
    ----------------------------------------------  
    
     --verifier si le PDL est affecté a une organisation
     select max(spo.org_id)
     into   v_org_id
     from   tecsptorg spo
     where  spo.spt_id = p_spt_id;
     
     if v_org_id is null then
       p_msg := 'Erreur : Le branchement n''est pas affectué à aucune organisation';
       return;
     end if;
     ---------------------------------
     
     --verifier si les vocabulaires necessaires existent
     select max(vow_id)
     into   v_vow_centre_id
     from   v_genvocword 
     where  voc_code='VOW_CENTRE'
     and    vow_code='PORTAIL_SND';
    
     select max(vow_id)
     into   v_vow_oridmd_id
     from   v_genvocword 
     where  voc_code='VOW_ORIDMD'
     and    vow_code='WEB';
     
     if v_vow_centre_id is null or v_vow_oridmd_id is null then
       p_msg := 'Erreur : Problème de paramétrage';
       return;
     end if;
     ---------------------------------
    
    --instanciation du Contact/Dossier/Processus
    Pk_WFCONTACT.CreateConDosWdoFromMCon(p_mcon_id,p_sag_id,v_par_id,p_spt_id,2,v_dos_id,v_wdo_id,p_msg);
    ----------------------
    
    if p_msg is null then
     --recuperer le contact
     select max(con_id)
     into   p_con_id
     from   wfhprocess
     where  dos_id = v_dos_id
     and    wdo_id = v_wdo_id;
     
     --MAJ info contact et dossier
     update wfcontact 
     set    con_portal_id = p_reclam_id,
            org_id = v_org_id,
            vow_centre = v_vow_centre_id,
            vow_oridmd = v_vow_oridmd_id,
            con_comment = p_comment
     where  con_id = p_con_id;
     
     update wfdossier
     set    org_id = v_org_id,
            dos_comment = p_comment
     where  dos_id = v_dos_id;
     -------------------------------------------------------  
     commit;
    else
      rollback;
    end if;
  Exception
    when others then
      ROLLBACK;
      if p_msg is null then
        p_msg := SQLCODE|| ' : ' ||  SUBSTR(SQLERRM, 1, 200);
      end if;
      p_msg := 'Erreur : '||p_msg;
  end CreateReclamation;
  
  Procedure SynchroniserReclamations
  (
    p_num_lot in varchar2,
    p_list_reclam_id in varchar2,
    p_list_mcon_id in varchar2,
    p_list_sag_id in varchar2,
    p_list_spt_id in varchar2,
    p_list_comment in varchar2
   )
   IS
    v_tab_reclam_id  DBMS_SQL.Varchar2_TABLE;
    v_tab_mcon_id    DBMS_SQL.NUMBER_TABLE;
    v_tab_sag_id     DBMS_SQL.NUMBER_TABLE;
    v_tab_spt_id     DBMS_SQL.NUMBER_TABLE;
    v_tab_comment    DBMS_SQL.Varchar2_TABLE;
    v_i              number;
    v_reclam_id      varchar2(400);
    v_mcon_id        number;
    v_sag_id         number;
    v_spt_id         number;
    v_con_id         number;
    v_comment        varchar2(4000);
    v_msg            varchar2(4000);
   BEGIN
      v_tab_reclam_id := pk_genutility.ParseTableCharFromList(p_list_reclam_id,';');
      v_tab_mcon_id := pk_genutility.ParseTableFromList(p_list_mcon_id, ';');
      v_tab_sag_id := pk_genutility.ParseTableFromList(p_list_sag_id, ';');
      v_tab_spt_id := pk_genutility.ParseTableFromList(p_list_spt_id, ';');
      v_tab_comment := pk_genutility.ParseTableCharFromList(p_list_comment, ';');
      for v_i in 1 .. v_tab_reclam_id.count loop
         v_reclam_id := v_tab_reclam_id(v_i);
         v_mcon_id := v_tab_mcon_id(v_i);
         v_sag_id := v_tab_sag_id(v_i);
         v_spt_id := v_tab_spt_id(v_i);
         v_comment := v_tab_comment(v_i);
         v_con_id := null;
         v_msg := null;
         CreateReclamation(v_reclam_id,v_mcon_id,v_sag_id,v_spt_id,v_comment,v_con_id,v_msg);
         
         insert into prttmpreclamation(reclam_id, num_lot, mcon_id, sag_id, spt_id,con_id, msg)
                                values(v_reclam_id, p_num_lot, v_mcon_id, v_sag_id, v_spt_id, v_con_id, v_msg);        
      end loop;
      commit;
   END;
   
END PK_PRTPRESTATION;

