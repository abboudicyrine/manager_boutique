create or replace PACKAGE BODY PK_PRTPAYEMENT AS
 PROCEDURE EncaissementWebSMT
  (
    p_csh_id          out number,
    p_list_deb_id     in varchar2,
    p_date            in date,
    p_montant         in number,
    p_autorisation    in varchar2,
    p_type            in varchar2 default 'SPS'
  ) IS
    v_vow_camtp      number;
    v_pym_id         number;
    v_cur_id         number;
    v_cah_id         number;
    v_css_id         number;
    v_cam_id         number;
    v_par_id         number;
    v_pcd_id         number;
    v_retval         DBMS_SQL.NUMBER_TABLE;
    v_retamount      DBMS_SQL.Varchar2_TABLE;
    v_i              number;
    v_deb_id         number;
    v_amount_fact    number;
    v_amount_pbd     number;
    v_pbd_id         number;
    v_deb_devis_id   number;
    v_pcd_id2        number;
    v_amount_web     number;
    v_amount_rst     number;
    v_amount_cash    number;
    v_pcd_id3        number;
    v_sag_id         number;
    v_aco_id         number;
    v_org_id         number;
    v_adr_id         number;
    v_vow_settlemode number;
    v_deb_el_id      number;
    v_deb_el_refe    varchar2(400);
    v_par_el_id      number;
    v_bil_cancel_id  number;
    v_message        varchar2(400);
    v_credit         number;
    v_error          number;
  BEGIN
    --Recuperation du type d'encaissement
    SELECT
        MAX(w.vow_id)
    INTO v_vow_camtp
    FROM
        genvocword w,
        genvoc     v
    WHERE
            v.voc_code = 'VOW_CAMTP'
        AND v.voc_id = w.voc_id
        AND w.vow_code = '3';

    IF v_vow_camtp IS NULL THEN
        INSERT INTO prtprobenc (
            prp_autorisation,
            prp_message,
            prp_date,
            prp_etat
        ) VALUES (
            p_autorisation,
            'Problème recupération de type encaissement',
            sysdate,
            0
        );

        COMMIT;
        RETURN;
    END IF;
  
    --Recuperation du mode de reglement
    IF p_type = 'SPS' THEN
        SELECT
            MAX(pym_id)
        INTO v_pym_id
        FROM
            paymentmethod
        WHERE
            pym_code = 'WEB';

    ELSE
        SELECT
            MAX(pym_id)
        INTO v_pym_id
        FROM
            paymentmethod
        WHERE
            pym_code = 'WEBE';

    END IF;

    IF v_pym_id IS NULL THEN
        INSERT INTO prtprobenc (
            prp_autorisation,
            prp_message,
            prp_date,
            prp_etat
        ) VALUES (
            p_autorisation,
            'Problème recupération mode de reglement WEB',
            sysdate,
            0
        );

        COMMIT;
        RETURN;
    END IF;
  
    --Recuperation du devise dinars
    SELECT
        MAX(cur_id)
    INTO v_cur_id
    FROM
        paycurrency
    WHERE
        cur_code = '788';

    IF v_pym_id IS NULL THEN
        INSERT INTO prtprobenc (
            prp_autorisation,
            prp_message,
            prp_date,
            prp_etat
        ) VALUES (
            p_autorisation,
            'Problème recupération devise',
            sysdate,
            0
        );

        COMMIT;
        RETURN;
    END IF;
  
    --Recuperation du caisse
    SELECT
        MAX(cah_id)
    INTO v_cah_id
    FROM
        paycashdesk,
        genparam prm
    WHERE
        cah_code = 'CAISSE_WEB';

    IF v_cah_id IS NULL THEN
        INSERT INTO prtprobenc (
            prp_autorisation,
            prp_message,
            prp_date,
            prp_etat
        ) VALUES (
            p_autorisation,
            'Problème recupération du caisse WEB',
            sysdate,
            0
        );

        COMMIT;
        RETURN;
    END IF;

    SELECT
        MAX(par_id)
    INTO v_par_id
    FROM
        genparty
    WHERE
        par_refe = 'WEB';
  
    --Recuperation/Ouverture session caisse web
    SELECT
        MAX(css_id)
    INTO v_css_id
    FROM
        paycashdesksession s
    WHERE
            s.cah_id = v_cah_id
        AND trunc(s.css_startdt) = trunc(sysdate)
        AND s.css_enddt IS NULL;

    IF ( v_css_id IS NULL ) THEN
        BEGIN
            UPDATE paycashdesksession s
            SET
                s.css_enddt = sysdate,
                s.css_clojou = 1,
                s.css_clo_id = s.css_id
            WHERE
                    s.cah_id = v_cah_id
                AND s.css_enddt IS NULL;

        EXCEPTION
            WHEN OTHERS THEN
                NULL;
        END;

        SELECT
            seq_paycashdesksession.NEXTVAL
        INTO v_css_id
        FROM
            dual;

        INSERT INTO paycashdesksession (
            css_id,
            cah_id,
            use_id,
            css_startdt,
            css_amountstart,
            css_credt,
            css_updtby
        ) VALUES (
            v_css_id,
            v_cah_id,
            1,
            sysdate,
            0,
            sysdate,
            1
        );

    END IF;
  
    --Ajouter un mouvement caisse
    pk_paycashdeskmove.add(v_cam_id, v_css_id, p_date, p_montant, v_vow_camtp,
                          1);
    UPDATE paycashdeskmove cam
    SET
        cam.cam_refe = 'WEB AUTH = ' || p_autorisation
    WHERE
        cam.cam_id = v_cam_id;
  
    --Ajouter l'encaissement
    pk_paycashing.add(p_csh_id, NULL, p_date, v_pym_id, v_cam_id,
                     NULL, 0, v_par_id, p_montant, v_cur_id,
                     p_autorisation, NULL, NULL, 1);

    v_retval := pk_genutility.parsetablefromlist(p_list_deb_id, ';');
    v_amount_rst := p_montant;
    --v_retamount := pk_genutility.ParseTableCharFromList(p_list_deb_amount,';');
    for v_i in 1 .. v_retval.count loop
      v_deb_id     := v_retval(v_i);
      --v_amount_web := pk_genutility.ToNumber(v_retamount(v_i));
      select bil.bil_cancel_id,
             deb.deb_amountinit - nvl(deb.deb_amount_cash, 0),
             nvl(pbd.pbd_amountremain, 0),
             nvl(nvl(pbd.pbd_crht, 0) + nvl(pbd.pbd_crtva, 0), 0),
             pbd.pbd_id
      into   v_bil_cancel_id,
             v_amount_fact,
             v_amount_pbd,
             v_credit,
             v_pbd_id
      from   gendebt             deb,
             genbill             bil,
             genpayschedbrdetail pbd
      where  deb.deb_id = v_deb_id
      and    bil.deb_id = deb.deb_id
      and    deb.pbd_id = pbd.pbd_id(+);
     
      v_amount_cash := 0;
    
      if v_bil_cancel_id is null then
        --insertion de l'encaissement facture_devis
        if v_pbd_id is not null and v_amount_pbd > 0 then
          select deb_id
          into   v_deb_devis_id
          from   genpayschedbrdetail pbd,
                 genpayschedbr       pab
          where  pbd.pbd_id = v_pbd_id
          and    pbd.pab_id = pab.pab_id;
          v_amount_cash := v_amount_pbd;
          pk_paycashdebt.Add(v_pcd_id2
                            ,v_deb_devis_id
                            ,p_date
                            ,v_amount_cash
                            ,v_cam_id
                            ,1);
                            
            update paycashdebt
            set    pbd_id = v_pbd_id
            where  pcd_id = v_pcd_id2;
          
            update gendebt deb
            set    deb.deb_amount_cash = nvl(deb.deb_amount_cash, 0) + v_credit
            where  deb.deb_id = v_deb_devis_id;
          
            update genpayschedbrdetail pbd
            set    pbd.pbd_amountremain = pbd.pbd_amountremain - v_amount_cash
            where  pbd.pbd_id = v_pbd_id;
            
            v_amount_rst  := v_amount_rst - v_amount_pbd;
          end if;
        end if;
      
        --insertion de l'encaissement facture
        if v_amount_rst > 0 and v_amount_fact > 0 then
          if v_amount_rst >= v_amount_fact then
            v_amount_cash := v_amount_fact;
            v_amount_rst  := v_amount_rst - v_amount_fact;
          else
            v_amount_cash := v_amount_rst;
            v_amount_rst  := 0;
          end if;
          pk_paycashdebt.Add(v_pcd_id
                            ,v_deb_id
                            ,p_date
                            ,v_amount_cash
                            ,v_cam_id
                            ,1);
        
          update gendebt deb
          set    deb.deb_amount_cash = nvl(deb.deb_amount_cash, 0) + v_amount_cash
          where  deb.deb_id = v_deb_id;
        end if;
    end loop;
    if v_amount_rst > 0 then
        select org_id,
               par_id,
               adr_id,
               aco_id,
               sag_id
        into   v_org_id,
               v_par_id,
               v_adr_id,
               v_aco_id,
               v_sag_id
        from   gendebt
        where  deb_id = v_deb_id;
        CreateEL(v_deb_el_id
                ,v_org_id
                ,v_par_id
                ,v_adr_id
                ,p_date
                ,v_aco_id
                ,v_sag_id
                ,v_amount_rst);
        pk_paycashdebt.Add(v_pcd_id3
                          ,v_deb_el_id
                          ,p_date
                          ,v_amount_rst
                          ,v_cam_id
                          ,1);
      end if;
  exception
    when others then
p_csh_id := NULL;

ROLLBACK;

v_message := sqlcode
             || ' : '
             || substr(sqlerrm, 1, 200);

end;
  ----------------------------------------
    PROCEDURE encaissementweb (
        p_csh_id          OUT NUMBER,
        p_list_deb_id     IN VARCHAR2,
        p_list_deb_amount IN VARCHAR2,
        p_date            IN DATE,
        p_montant         IN NUMBER,
        p_autorisation    IN VARCHAR2,
        p_type            IN VARCHAR2 DEFAULT 'SPS'
    ) IS

        v_vow_camtp      NUMBER;
        v_pym_id         NUMBER;
        v_cur_id         NUMBER;
        v_cah_id         NUMBER;
        v_css_id         NUMBER;
        v_cam_id         NUMBER;
        v_par_id         NUMBER;
        v_pcd_id         NUMBER;
        v_retval         dbms_sql.number_table;
        v_retamount      dbms_sql.varchar2_table;
        v_i              NUMBER;
        v_deb_id         NUMBER;
        v_amount_fact    NUMBER;
        v_amount_pbd     NUMBER;
        v_pbd_id         NUMBER;
        v_deb_devis_id   NUMBER;
        v_pcd_id2        NUMBER;
        v_amount_web     NUMBER;
        v_amount_rst     NUMBER;
        v_amount_cash    NUMBER;
        v_pcd_id3        NUMBER;
        v_sag_id         NUMBER;
        v_aco_id         NUMBER;
        v_org_id         NUMBER;
        v_adr_id         NUMBER;
        v_vow_settlemode NUMBER;
        v_deb_el_id      NUMBER;
        v_deb_el_refe    VARCHAR2(400);
        v_par_el_id      NUMBER;
        v_bil_cancel_id  NUMBER;
        v_message        VARCHAR2(400);
        v_credit         NUMBER;
        v_error          NUMBER;
    BEGIN
    --Recuperation du type d'encaissement
        SELECT
            MAX(w.vow_id)
        INTO v_vow_camtp
        FROM
            genvocword w,
            genvoc     v
        WHERE
                v.voc_code = 'VOW_CAMTP'
            AND v.voc_id = w.voc_id
                AND w.vow_code = '3';

        IF v_vow_camtp IS NULL THEN
            INSERT INTO prtprobenc (
                prp_autorisation,
                prp_message,
                prp_date,
                prp_etat
            ) VALUES (
                p_autorisation,
                'Problème recupération de type encaissement',
                sysdate,
                0
            );

            COMMIT;
            RETURN;
        END IF;
  
    --Recuperation du mode de reglement
        IF p_type = 'SPS' THEN
            SELECT
                MAX(pym_id)
            INTO v_pym_id
            FROM
                paymentmethod
            WHERE
                pym_code = 'WEB';

        ELSE
            SELECT
                MAX(pym_id)
            INTO v_pym_id
            FROM
                paymentmethod
            WHERE
                pym_code = 'WEBE';

        END IF;

        IF v_pym_id IS NULL THEN
            INSERT INTO prtprobenc (
                prp_autorisation,
                prp_message,
                prp_date,
                prp_etat
            ) VALUES (
                p_autorisation,
                'Problème recupération mode de reglement WEB',
                sysdate,
                0
            );

            COMMIT;
            RETURN;
        END IF;
  
    --Recuperation du devise dinars
        SELECT
            MAX(cur_id)
        INTO v_cur_id
        FROM
            paycurrency
        WHERE
            cur_code = '788';

        IF v_pym_id IS NULL THEN
            INSERT INTO prtprobenc (
                prp_autorisation,
                prp_message,
                prp_date,
                prp_etat
            ) VALUES (
                p_autorisation,
                'Problème recupération devise',
                sysdate,
                0
            );

            COMMIT;
            RETURN;
        END IF;
  
    --Recuperation du caisse
        SELECT
            MAX(cah_id)
        INTO v_cah_id
        FROM
            paycashdesk,
            genparam prm
        WHERE
            cah_code = 'CAISSE_WEB';

        IF v_cah_id IS NULL THEN
            INSERT INTO prtprobenc (
                prp_autorisation,
                prp_message,
                prp_date,
                prp_etat
            ) VALUES (
                p_autorisation,
                'Problème recupération du caisse WEB',
                sysdate,
                0
            );

            COMMIT;
            RETURN;
        END IF;

        SELECT
            MAX(par_id)
        INTO v_par_id
        FROM
            genparty
        WHERE
            par_refe = 'WEB';
  
    --Recuperation/Ouverture session caisse web
        SELECT
            MAX(css_id)
        INTO v_css_id
        FROM
            paycashdesksession s
        WHERE
                s.cah_id = v_cah_id
            AND trunc(s.css_startdt) = trunc(sysdate)
                AND s.css_enddt IS NULL;

        IF ( v_css_id IS NULL ) THEN
            BEGIN
                UPDATE paycashdesksession s
                SET
                    s.css_enddt = sysdate,
                    s.css_clojou = 1,
                    s.css_clo_id = s.css_id
                WHERE
                        s.cah_id = v_cah_id
                    AND s.css_enddt IS NULL;

            EXCEPTION
                WHEN OTHERS THEN
                    NULL;
            END;

            SELECT
                seq_paycashdesksession.NEXTVAL
            INTO v_css_id
            FROM
                dual;

            INSERT INTO paycashdesksession (
                css_id,
                cah_id,
                use_id,
                css_startdt,
                css_amountstart,
                css_credt,
                css_updtby
            ) VALUES (
                v_css_id,
                v_cah_id,
                1,
                sysdate,
                0,
                sysdate,
                1
            );

        END IF;
  
    --Tester s'il ya un encaissement web avec le meme code autorisation
    /*select max(csh.csh_id)
    into   p_csh_id
    from   paycashing csh,
           paycashdeskmove cam,
           paycashdesksession css,
           paycashdesk cah
    where  csh.csh_bankdocument = p_autorisation
    and    csh.cam_id = cam.cam_id
    and    cam.css_id = css.css_id
    and    css.cah_id = cah.cah_id
    and    cah.cah_code = 'CAISSE_WEB';
    if p_csh_id is not null then
      insert into prtprobenc(prp_autorisation,prp_message,prp_date,prp_etat)
                      values(p_autorisation,'Encaissement WEB avec meme numéro autorisation existe déjà',sysdate,0);
      commit;
      return;
    end if;*/
  
    --Ajouter un mouvement caisse
        pk_paycashdeskmove.add(v_cam_id, v_css_id, p_date, p_montant, v_vow_camtp,
                              1);
        UPDATE paycashdeskmove cam
        SET
            cam.cam_refe = 'WEB AUTH = ' || p_autorisation
        WHERE
            cam.cam_id = v_cam_id;
  
    --Ajouter l'encaissement
        pk_paycashing.add(p_csh_id, NULL, p_date, v_pym_id, v_cam_id,
                         NULL, 0, v_par_id, p_montant, v_cur_id,
                         p_autorisation, NULL, NULL, 1);

        v_retval := pk_genutility.parsetablefromlist(p_list_deb_id, ';');
        v_retamount := pk_genutility.parsetablecharfromlist(p_list_deb_amount, ';');
        FOR v_i IN 1..v_retval.count LOOP
            v_deb_id := v_retval(v_i);
            v_amount_web := pk_genutility.tonumber(v_retamount(v_i));
            SELECT
                bil.bil_cancel_id,
                deb.deb_amountinit - nvl(deb.deb_amount_cash, 0),
                nvl(pbd.pbd_amountremain, 0),
                nvl(nvl(pbd.pbd_crht, 0) + nvl(pbd.pbd_crtva, 0), 0),
                pbd.pbd_id
            INTO
                v_bil_cancel_id,
                v_amount_fact,
                v_amount_pbd,
                v_credit,
                v_pbd_id
            FROM
                gendebt             deb,
                genbill             bil,
                genpayschedbrdetail pbd
            WHERE
                    deb.deb_id = v_deb_id
                AND bil.deb_id = deb.deb_id
                    AND deb.pbd_id = pbd.pbd_id (+);

            v_error := 0;
            v_amount_rst := v_amount_web;
            v_amount_cash := 0;
            IF v_bil_cancel_id IS NULL THEN
        --insertion de l'encaissement facture_devis
                IF
                    v_pbd_id IS NOT NULL
                    AND v_amount_pbd > 0
                THEN
                    SELECT
                        deb_id
                    INTO v_deb_devis_id
                    FROM
                        genpayschedbrdetail pbd,
                        genpayschedbr       pab
                    WHERE
                            pbd.pbd_id = v_pbd_id
                        AND pbd.pab_id = pab.pab_id;

                    IF v_amount_web >= v_amount_pbd THEN
                        v_amount_cash := v_amount_pbd;
                        v_amount_rst := v_amount_web - v_amount_pbd;
                    ELSE
            --Pas d'encaissement partiel pour la part
                        v_error := 1;
            /*v_amount_cash := v_amount_pbd;
            v_amount_rst  := 0;*/
                    END IF;

                    IF v_error = 0 THEN
                        pk_paycashdebt.add(v_pcd_id2, v_deb_devis_id, p_date, v_amount_cash, v_cam_id,
                                          1);
                        UPDATE paycashdebt
                        SET
                            pbd_id = v_pbd_id
                        WHERE
                            pcd_id = v_pcd_id2;

                        UPDATE gendebt deb
                        SET
                            deb.deb_amount_cash = nvl(deb.deb_amount_cash, 0) + v_credit
                        WHERE
                            deb.deb_id = v_deb_devis_id;

                        UPDATE genpayschedbrdetail pbd
                        SET
                            pbd.pbd_amountremain = pbd.pbd_amountremain - v_amount_cash
                        WHERE
                            pbd.pbd_id = v_pbd_id;

                    END IF;

                END IF;
      
        --insertion de l'encaissement facture
                IF
                    v_amount_rst > 0
                    AND v_amount_fact > 0
                THEN
                    IF v_amount_rst >= v_amount_fact THEN
                        v_amount_cash := v_amount_fact;
                        v_amount_rst := v_amount_rst - v_amount_fact;
                    ELSE
                        v_amount_cash := v_amount_rst;
                        v_amount_rst := 0;
                    END IF;

                    pk_paycashdebt.add(v_pcd_id, v_deb_id, p_date, v_amount_cash, v_cam_id,
                                      1);
                    UPDATE gendebt deb
                    SET
                        deb.deb_amount_cash = nvl(deb.deb_amount_cash, 0) + v_amount_cash
                    WHERE
                        deb.deb_id = v_deb_id;

                END IF;

            END IF;

            IF v_amount_rst > 0 THEN
                SELECT
                    org_id,
                    par_id,
                    adr_id,
                    aco_id,
                    sag_id
                INTO
                    v_org_id,
                    v_par_id,
                    v_adr_id,
                    v_aco_id,
                    v_sag_id
                FROM
                    gendebt
                WHERE
                    deb_id = v_deb_id;

                createel(v_deb_el_id, v_org_id
                --hkh 01/07/2020 : correction v_par_id au lieu de v_par_el_id

                , v_par_id, v_adr_id, p_date,
                        v_aco_id, v_sag_id, v_amount_rst);

                pk_paycashdebt.add(v_pcd_id3, v_deb_el_id, p_date, v_amount_rst, v_cam_id,
                                  1);
            END IF;

        END LOOP;

    EXCEPTION
        WHEN OTHERS THEN
            p_csh_id := NULL;
            ROLLBACK;
            v_message := sqlcode
                         || ' : '
                         || substr(sqlerrm, 1, 200);
    END;

    PROCEDURE payementancienweb (
        p_parms IN NUMBER
    ) IS

        CURSOR c1 IS
        SELECT
            TRIM(tmp.idsic)          idsic,
            TRIM(tmp.date_pay)       date_pay,
            TRIM(tmp.temps_pay)      temps_pay,
            TRIM(tmp.montant)        montant,
            TRIM(tmp.id_transact)    id_transact,
            TRIM(upper(tmp.authidz)) authidz,
            tmp.rowid                row_id
        FROM
            prttmpancien tmp
        WHERE
            tmp.csh_id IS NULL
            AND NOT EXISTS (
                SELECT
                    1
                FROM
                    paycashdeskmove cam,
                    paycashdebt     pcd
                WHERE
                        pcd.deb_id = to_number(TRIM(tmp.idsic))
                    AND cam.cam_id = pcd.cam_id
                        AND 'WEB AUTH = ' || TRIM(tmp.id_transact) = cam.cam_refe
            );

        v_csh_id NUMBER;
        v_date   DATE;
    BEGIN
        IF p_parms <> 3 THEN
            RETURN;
        END IF;
        FOR s1 IN c1 LOOP
            BEGIN
        --encaisement
                v_date := to_date(s1.date_pay
                                  || ' '
                                  || s1.temps_pay, 'dd/mm/yyyy hh24:mi:ss');

                pk_prtpayement.encaissementweb(p_csh_id => v_csh_id, p_list_deb_id => s1.idsic, p_list_deb_amount => to_number(s1.montant) /
                1000, p_date => sysdate, p_montant => to_number(s1.montant) / 1000,
                                              p_autorisation => s1.id_transact, p_type => s1.authidz);

                UPDATE prttmpancien
                SET
                    csh_id = v_csh_id
                WHERE
                    ROWID = s1.row_id;

                COMMIT;
            EXCEPTION
                WHEN OTHERS THEN
                    NULL;
            END;
        END LOOP;

        end;
    END pk_prtpayement;

