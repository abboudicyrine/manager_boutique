declare
   v_vow_id number;
   v_voc_id number;
begin
    select max(vow_id)
    into   v_vow_id
    from   v_genvocword 
    where  voc_code='VOW_CENTRE'
    and    vow_code='PORTAIL_ONAS';
    
    if v_vow_id is null then
        select seq_genvocword.nextval into v_vow_id from dual;
        select voc_id into v_voc_id from genvoc where voc_code='VOW_CENTRE';
        insert into  genvocword(vow_id,
                               voc_id,
                               vow_code,
                               vow_name,
                               vow_printname,
                               vow_icode,
                               vow_name_a,
                               vow_printname_a
                               )
                        values(v_vow_id,
                               v_voc_id,
                               'PORTAIL_ONAS',
                               'Portail ONAS',
                               'Portail ONAS',
                               'PORTAIL_ONAS',
                               'بوابة ',
                               'بوابة '
                               );
         commit;                       
    end if;
end;