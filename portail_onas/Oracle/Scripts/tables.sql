create table PRTPROBENC
(
  prp_autorisation VARCHAR2(400),
  prp_message      VARCHAR2(4000),
  prp_date         DATE,
  prp_etat         NUMBER(1)
);
create table PRTTMPANCIEN
(
  idsic       VARCHAR2(400),
  date_pay    VARCHAR2(400),
  temps_pay   VARCHAR2(400),
  montant     VARCHAR2(400),
  id_transact VARCHAR2(400),
  authidz     VARCHAR2(400),
  csh_id      NUMBER(10)
);
create table PRTUSER
(
  pus_id        NUMBER(10) not null,
  pus_reference VARCHAR2(400) not null,
  pus_login     VARCHAR2(400) not null,
  pus_password  VARCHAR2(400) not null,
  pus_fname     VARCHAR2(400),
  pus_lname     VARCHAR2(400),
  pus_adress    VARCHAR2(400),
  pus_tel       VARCHAR2(400),
  pus_status    NUMBER(1),
  pus_credt     DATE default sysdate
);
alter table PRTUSER
  add constraint PRTUSER_PK primary key (PUS_ID);
create table PRTUSERPDL
(
  pup_id NUMBER(10) not null,
  pus_id NUMBER(10) not null,
  spt_id NUMBER(10),
  sag_id NUMBER(10)
);
alter table PRTUSERPDL
  add constraint PRTUSERPDL_PK primary key (PUP_ID);
alter table PRTUSERPDL
  add constraint PRTUSERPDL_PRTUSER_FK1 foreign key (PUS_ID)
  references PRTUSER (PUS_ID);
alter table PRTUSERPDL
  add constraint PRTUSERPDL_TECSERVICEPOIN_FK1 foreign key (SPT_ID)
  references TECSERVICEPOINT (SPT_ID);
alter table PRTUSERPDL
  add constraint PRTUSERPDL_TECSERVICEPOIN_FK2 foreign key (SAG_ID)
  references AGRSERVICEAGR (SAG_ID);