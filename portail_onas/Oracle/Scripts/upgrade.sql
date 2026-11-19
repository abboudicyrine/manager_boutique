--Ajouter une colonne pour le sauvegarde de l'id PORTAIL du reclamation
alter table wfcontact add con_portal_id varchar(400);
comment on column wfcontact.con_portal_id is 'Identifiant de la réclamation dans la base portail MONGODB';
--Ajouter table tempo pour la synchro des reclamation 
create table prttmpreclamation
(
 reclam_id varchar2(400) not null,
 num_lot varchar2(400) not null,
 mcon_id number not null,
 sag_id number,
 spt_id number,
 con_id number,
 msg varchar2(4000)
);
comment on table prttmpreclamation is 'table temporaire pour la synchronisation des reclamation PORTAILWEB';

comment on column prttmpreclamation.reclam_id is 'identifiant PORTAILWEB de la reclamation';
comment on column prttmpreclamation.num_lot is 'numero du lot de synchronisation';
comment on column prttmpreclamation.mcon_id is 'identifiant du modele contact';
comment on column prttmpreclamation.sag_id is 'identifiant du contrat de la reclamation';
comment on column prttmpreclamation.spt_id is 'identifiant du point de comptage de la reclamation';
comment on column prttmpreclamation.con_id is 'identifiant du contact généré de la reclamation';
comment on column prttmpreclamation.msg is 'Message ERREUR de la génération';

--Ajouter le code ONAS dans la table Utilisateur PORTAIL
alter table prtuser add pus_codeonas varchar2(400);
comment on column prtuser.pus_codeonas is 'Code ONAS pour les compte des clients purement ONAS';

--Ajouter Type piece et num piece identite
alter table prtuser add pus_tpi varchar2(20);
comment on column prtuser.pus_tpi is 'Type du piece d''identite';
alter table prtuser add pus_npi varchar2(400);
comment on column prtuser.pus_npi is 'Numero du piece d''identite';
alter table prtuser add constraint uk_piece_identite unique(pus_tpi,pus_npi); 

-----------------
alter table prtuserpdl add sag_refe_sonede varchar2(400);
 
