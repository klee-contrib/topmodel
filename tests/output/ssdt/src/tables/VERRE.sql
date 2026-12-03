----
---- ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
----

-- ===========================================================================================
--  Description          : Création de la table VERRE.
-- ===========================================================================================

create table VERRE (
	VSL_ID int,
	VSL_DESCRIPTION varchar(100) not null,
	LIE_ID int,
	VRR_A_PIED boolean not null,
	constraint PK_VERRE primary key clustered (VSL_ID asc),
	constraint FK_VERRE_LIE_ID foreign key (LIE_ID) references LIEU (LIE_ID))
go

/* Index sur la colonne de clé étrangère VERRE.LIE_ID */
create nonclustered index IDX_VRR_LIE_ID_FK
	on VERRE (LIE_ID asc)
go

/**
  * Commentaires pour la table VERRE
 **/
execute sp_addextendedproperty 'MS_Description', 'Verre.', 'SCHEMA', 'dbo', 'TABLE', 'VERRE'
go
execute sp_addextendedproperty 'MS_Description', 'Id de la vaisselle', 'SCHEMA', 'dbo', 'TABLE', 'VERRE', 'COLUMN', 'VSL_ID'
go
execute sp_addextendedproperty 'MS_Description', 'Description de la vaisselle.', 'SCHEMA', 'dbo', 'TABLE', 'VERRE', 'COLUMN', 'VSL_DESCRIPTION'
go
execute sp_addextendedproperty 'MS_Description', 'Restaurant auquel appartient la table', 'SCHEMA', 'dbo', 'TABLE', 'VERRE', 'COLUMN', 'LIE_ID'
go
execute sp_addextendedproperty 'MS_Description', 'Si le verre est à pied ou non.', 'SCHEMA', 'dbo', 'TABLE', 'VERRE', 'COLUMN', 'VRR_A_PIED'
go
