----
---- ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
----

-- ===========================================================================================
--  Description          : Création de la table CATEGORIE_PLAT.
-- ===========================================================================================

create table CATEGORIE_PLAT (
	CAT_CODE varchar(10),
	CAT_LIBELLE varchar(100) not null,
	CAT_ORDRE int not null,
	CAT_PRIX_MOYEN decimal,
	constraint PK_CATEGORIE_PLAT primary key clustered (CAT_CODE asc),
	constraint UK_CATEGORIE_PLAT_CAT_ORDRE unique nonclustered (CAT_ORDRE asc))
go

create nonclustered index IDX_CAT_CAT_LIBELLE
	on CATEGORIE_PLAT (CAT_LIBELLE asc)
go

/**
  * Commentaires pour la table CATEGORIE_PLAT
 **/
execute sp_addextendedproperty 'MS_Description', 'Catégorie de plat', 'SCHEMA', 'dbo', 'TABLE', 'CATEGORIE_PLAT'
go
execute sp_addextendedproperty 'MS_Description', 'Code de catégorie de plat.', 'SCHEMA', 'dbo', 'TABLE', 'CATEGORIE_PLAT', 'COLUMN', 'CAT_CODE'
go
execute sp_addextendedproperty 'MS_Description', 'Libellé de catégorie de plat.', 'SCHEMA', 'dbo', 'TABLE', 'CATEGORIE_PLAT', 'COLUMN', 'CAT_LIBELLE'
go
execute sp_addextendedproperty 'MS_Description', 'Ordre d''affichage dans le menu.', 'SCHEMA', 'dbo', 'TABLE', 'CATEGORIE_PLAT', 'COLUMN', 'CAT_ORDRE'
go
execute sp_addextendedproperty 'MS_Description', 'Prix moyen de la catégorie, à titre indicatif.', 'SCHEMA', 'dbo', 'TABLE', 'CATEGORIE_PLAT', 'COLUMN', 'CAT_PRIX_MOYEN'
go
