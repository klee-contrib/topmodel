----
---- ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
----

-- ===========================================================================================
--  Description          : Création de la table COUVERT.
-- ===========================================================================================

create table COUVERT (
	VSL_ID int,
	VSL_DESCRIPTION varchar(100) not null,
	LIE_ID int,
	constraint PK_COUVERT primary key clustered (VSL_ID asc),
	constraint FK_COUVERT_LIE_ID foreign key (LIE_ID) references LIEU (LIE_ID))
go

/* Index sur la colonne de clé étrangère COUVERT.LIE_ID */
create nonclustered index IDX_CVT_LIE_ID_FK
	on COUVERT (LIE_ID asc)
go

/**
  * Commentaires pour la table COUVERT
 **/
execute sp_addextendedproperty 'MS_Description', 'Couvert.', 'SCHEMA', 'dbo', 'TABLE', 'COUVERT'
go
execute sp_addextendedproperty 'MS_Description', 'Id de la vaisselle', 'SCHEMA', 'dbo', 'TABLE', 'COUVERT', 'COLUMN', 'VSL_ID'
go
execute sp_addextendedproperty 'MS_Description', 'Description de la vaisselle.', 'SCHEMA', 'dbo', 'TABLE', 'COUVERT', 'COLUMN', 'VSL_DESCRIPTION'
go
execute sp_addextendedproperty 'MS_Description', 'Restaurant auquel appartient la table', 'SCHEMA', 'dbo', 'TABLE', 'COUVERT', 'COLUMN', 'LIE_ID'
go
