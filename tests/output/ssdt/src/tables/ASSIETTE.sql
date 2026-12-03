----
---- ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
----

-- ===========================================================================================
--  Description          : Création de la table ASSIETTE.
-- ===========================================================================================

create table ASSIETTE (
	VSL_ID int,
	VSL_DESCRIPTION varchar(100) not null,
	LIE_ID int,
	AST_TAILLE int not null,
	constraint PK_ASSIETTE primary key clustered (VSL_ID asc),
	constraint FK_ASSIETTE_LIE_ID foreign key (LIE_ID) references LIEU (LIE_ID))
go

/**
  * Création de la séquence pour la clé primaire de la table VAISSELLE
 **/
create sequence SEQ_VAISSELLE as int start with 1000 increment by 50
go

/* Index sur la colonne de clé étrangère ASSIETTE.LIE_ID */
create nonclustered index IDX_AST_LIE_ID_FK
	on ASSIETTE (LIE_ID asc)
go

/**
  * Commentaires pour la table ASSIETTE
 **/
execute sp_addextendedproperty 'MS_Description', 'Assiette.', 'SCHEMA', 'dbo', 'TABLE', 'ASSIETTE'
go
execute sp_addextendedproperty 'MS_Description', 'Id de la vaisselle', 'SCHEMA', 'dbo', 'TABLE', 'ASSIETTE', 'COLUMN', 'VSL_ID'
go
execute sp_addextendedproperty 'MS_Description', 'Description de la vaisselle.', 'SCHEMA', 'dbo', 'TABLE', 'ASSIETTE', 'COLUMN', 'VSL_DESCRIPTION'
go
execute sp_addextendedproperty 'MS_Description', 'Restaurant auquel appartient la table', 'SCHEMA', 'dbo', 'TABLE', 'ASSIETTE', 'COLUMN', 'LIE_ID'
go
execute sp_addextendedproperty 'MS_Description', 'Taille de l''assiette.', 'SCHEMA', 'dbo', 'TABLE', 'ASSIETTE', 'COLUMN', 'AST_TAILLE'
go
