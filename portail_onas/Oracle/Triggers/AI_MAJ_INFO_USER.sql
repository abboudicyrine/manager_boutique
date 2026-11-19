  CREATE OR REPLACE EDITIONABLE TRIGGER "GMF_CRM"."AI_MAJ_INFO_USER" 
  after insert on PRTUSER
  for each row
declare
  -- local variables here
  v_par_id number;    
  cursor lst_RefSnd_client(p_par_id number) is
    select spt_refe_sonede, spt_id, sag_id
      from (select t.spt_refe_sonede, t.spt_id_onas spt_id, null sag_id
              from repl_pdl_tournee t
             where t.par_id_onas = p_par_id
            union
            select null spt_refe_sonede, a.spt_id, a.sag_id
              from agrserviceagr a
             where a.cag_id in (select c.cag_id
                                  from agrcustomeragr c
                                 where c.par_id = p_par_id)
            union
            select null spt_refe_sonede, s.spt_id spt_id, null sag_id
              from tecpresptcontact s
             where s.par_id = p_par_id
               and not exists (select 1
                      from repl_pdl_tournee t
                     where t.spt_id_onas = s.spt_id)
               and s.spt_id is not null);
begin
  if :new.pus_tpi = 'SONEDE' then
    select p.par_id_onas
      into v_par_id
      from repl_pdl_tournee p
     where p.spt_refe_sonede = :new.pus_npi;
  elsif :new.pus_tpi = 'ONAS' then
    select c.par_id
      into v_par_id
      from tecpresptcontact c, tecservicepoint p
     where c.spt_id = p.spt_id
       and p.spt_refe = :new.pus_npi;
  elsif :new.pus_tpi = 'MATFISC' then
    select p.par_id
      into v_par_id
      from genparty p
     where p.par_refe = :new.pus_npi;
  elsif :new.pus_tpi = 'CIN' then
    select p.par_id
      into v_par_id
      from genparty p
     where p.par_refe = :new.pus_npi;   
  end if;
  if v_par_id is not null then
    for l in lst_RefSnd_client(v_par_id) loop
      insert into PRTUSERPDL
        (PUP_ID, PUS_ID, SPT_ID, SAG_ID, SAG_REFE_SONEDE)
      values
        (seq_prtuserpdl.nextval,
         :new.pus_id,
         l.spt_id,
         l.sag_id,
         l.spt_refe_sonede);
    end loop;
  end if;
end AI_MAJ_INFO_USER;
