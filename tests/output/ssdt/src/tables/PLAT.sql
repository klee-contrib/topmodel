----
---- ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
----

-- ===========================================================================================
--  Description          : Création de la table PLAT.
-- ===========================================================================================

create table PLAT (
	PLA_ID int,
	PLA_NOM varchar(100) not null,
	PLA_DESCRIPTION varchar(100),
	PLA_PRIX decimal not null,
	PLA_DISPONIBLE boolean not null default true,
	CAT_CODE varchar(10) not null,
	LIE_ID int not null,
	LIE_ID_CREATEUR int not null,
	PLA_DATE_CREATION timestamp not null,
	PBO_VOLUME int,
	PPR_VEGETARIEN boolean,
	CAT_CODE_ORIGINAL varchar(10),
	constraint PK_PLAT primary key clustered (PLA_ID asc),
	constraint FK_PLAT_CAT_CODE foreign key (CAT_CODE) references CATEGORIE_PLAT (CAT_CODE),
	constraint FK_PLAT_LIE_ID foreign key (LIE_ID) references LIEU (LIE_ID),
	constraint FK_PLAT_LIE_ID_CREATEUR foreign key (LIE_ID_CREATEUR) references LIEU (LIE_ID),
	constraint FK_PLAT_PRINCIPAL_CAT_CODE_ORIGINAL foreign key (CAT_CODE_ORIGINAL) references CATEGORIE_PLAT (CAT_CODE))
go

/**
  * Création de la séquence pour la clé primaire de la table PLAT
 **/
create sequence SEQ_PLAT as int start with 1000 increment by 50
go

/* Index sur la colonne de clé étrangère PLAT.CAT_CODE */
create nonclustered index IDX_PLA_CAT_CODE_FK
	on PLAT (CAT_CODE asc)
go

/* Index sur la colonne de clé étrangère PLAT.LIE_ID */
create nonclustered index IDX_PLA_LIE_ID_FK
	on PLAT (LIE_ID asc)
go

/* Index sur la colonne de clé étrangère PLAT.LIE_ID_CREATEUR */
create nonclustered index IDX_PLA_LIE_ID_CREATEUR_FK
	on PLAT (LIE_ID_CREATEUR asc)
go

/* Index sur la colonne de clé étrangère PLAT.CAT_CODE_ORIGINAL */
create nonclustered index IDX_PPR_CAT_CODE_ORIGINAL_FK
	on PLAT (CAT_CODE_ORIGINAL asc)
go

/**
  * Commentaires pour la table PLAT
 **/
execute sp_addextendedproperty 'MS_Description', 'Plat du menu', 'SCHEMA', 'dbo', 'TABLE', 'PLAT'
go
execute sp_addextendedproperty 'MS_Description', 'Identifiant du plat', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'PLA_ID'
go
execute sp_addextendedproperty 'MS_Description', 'Nom du plat', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'PLA_NOM'
go
execute sp_addextendedproperty 'MS_Description', 'Description du plat', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'PLA_DESCRIPTION'
go
execute sp_addextendedproperty 'MS_Description', 'Prix du plat', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'PLA_PRIX'
go
execute sp_addextendedproperty 'MS_Description', 'Indique si le plat est disponible', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'PLA_DISPONIBLE'
go
execute sp_addextendedproperty 'MS_Description', 'Catégorie du plat', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'CAT_CODE'
go
execute sp_addextendedproperty 'MS_Description', 'Restaurant proposant ce plat', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'LIE_ID'
go
execute sp_addextendedproperty 'MS_Description', 'Restaurant qui a créé ce plat', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'LIE_ID_CREATEUR'
go
execute sp_addextendedproperty 'MS_Description', 'Date de création de l''enregistrement', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'PLA_DATE_CREATION'
go
execute sp_addextendedproperty 'MS_Description', 'Volume de la boisson', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'PBO_VOLUME'
go
execute sp_addextendedproperty 'MS_Description', 'Si le plat est végétarien.', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'PPR_VEGETARIEN'
go
execute sp_addextendedproperty 'MS_Description', 'Catégorie du plat originale.', 'SCHEMA', 'dbo', 'TABLE', 'PLAT', 'COLUMN', 'CAT_CODE_ORIGINAL'
go
