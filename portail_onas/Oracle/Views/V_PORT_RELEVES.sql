CREATE OR REPLACE VIEW V_PORT_RELEVES AS
SELECT mrd.mrd_id id,
       mrd.spt_id idPdl,
       mrd.mrd_year annee,
       mrd.mrd_multicad periode,
       trunc(mrd.mrd_dt) jdate,
       mme2.mme_value ancienIdx,
       mme.mme_value nvlIdx,
       mme.mme_consum conso,
       nvl(mme.mme_deducemanual,0) correction,
       lower(pus.pus_login) usr,
       sag.sag_id idContrat
FROM   prtuser pus,
       prtuserpdl pup,
       agrserviceagr sag,
       tecmtrread mrd,
       tecmtrread mrd2,
       tecmtrmeasure mme,
       tecmtrmeasure mme2
WHERE  pus.pus_id = pup.pus_id
and    pup.sag_id = sag.sag_id
and    sag.spt_id = mrd.spt_id
AND    mrd.mrd_id = mme.mrd_id
AND    mme.meu_id= 5
AND    mrd.mrd_previous_id = mrd2.mrd_id
AND    mrd2.mrd_id = mme2.mrd_id
AND    mme2.meu_id= 5
AND    mrd.mrd_year in (EXTRACT(YEAR FROM sysdate)-1,EXTRACT(YEAR FROM sysdate))
AND    mrd.mrd_agrtype = 0
AND    mrd.mrd_techtype = 0
and    nvl(mrd.mrd_multicad,0)>0;
comment on table V_PORT_RELEVES is 'Vue portail des releves';
