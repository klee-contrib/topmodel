////
//// ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
////

export const restaurant = {
    avisClient: {
        approuve: "Approuve",
        clientId: "Client",
        commentaire: "Commentaire",
        dateAvis: "DateAvis",
        id: "Id",
        note: "Note",
        restaurantId: "Restaurant"
    },
    categoriePlat: {
        code: "Code",
        libelle: "Libelle",
        ordre: "Ordre",
        prixMoyen: "PrixMoyen",
        values: {
            Autre: "Autre",
            Boisson: "Boisson",
            Dessert: "Dessert",
            Entree: "Entrée",
            Principal: "Plat principal"
        }
    },
    categoriePlatRegion: {
        categoriePlatCode: "CategoriePlat",
        regionCode: "RegionCode"
    },
    client: {
        avisClients: "AvisClients",
        email: "Courriel",
        swileCardId: "SwileCard"
    },
    clientItem: {
        nomComplet: "NomComplet"
    },
    commande: {
        avisClientId: "AvisClient",
        clientId: "Client",
        dateCommande: "DateCommande",
        dateLivraison: "DateLivraison",
        id: "Id",
        lignes: "Lignes",
        montantTotal: "Montant total",
        reservationId: "Reservation",
        statutCommande: "StatutCommande",
        tableId: "TableId"
    },
    commandeRead: {
        reservation: "Reservation"
    },
    departement: {
        code: "Code",
        libelle: "Libelle",
        regionCode: "RegionCode",
        values: {
            HautsDeSeine: "Hauts de Seine",
            Paris: "Paris",
            SeineEtMarne: "Seine et Marne",
            SeineSaintDenis: "Seine Saint Denis"
        }
    },
    employe: {
        dateEmbauche: "DateEmbauche",
        dateNaissance: "DateNaissance",
        matricule: "Matricule",
        restaurantId: "Restaurant",
        salaire: "Salaire"
    },
    employeBase: {
        telephone: "Telephone"
    },
    employeItem: {
        autresEmployes: "AutresEmployes"
    },
    facture: {
        commandeId: "Commande",
        id: "Id",
        typeFactureCode: "TypeFactureCode"
    },
    lieu: {
        adresse: "Adresse",
        id: "Id",
        nom: "Nom"
    },
    ligneCommande: {
        commandeId: "Commande",
        id: "Id",
        platId: "Plat",
        prixTotal: "PrixTotal",
        prixUnitaire: "PrixUnitaire",
        quantite: "Quantite"
    },
    menu: {
        dateDebut: "DateDebut",
        dateFin: "DateFin",
        description: "Description",
        disponible: "Disponible",
        id: "Id",
        nom: "Nom",
        prix: "Prix",
        restaurantId: "Restaurant"
    },
    menuRead: {
        categoriesPlat: "CategoriesPlat",
        plats: "Plats"
    },
    nombreVuesBase: {
        nombreVues: "NombreVues"
    },
    paiement: {
        factureId: "Facture",
        swileCardId: "SwileCardId"
    },
    personne: {
        departementCode: "DepartementCode"
    },
    personneBase: {
        id: "Id",
        nom: "Nom",
        prenom: "Prénom"
    },
    personneItem: {
        id: "Id",
        nom: "Nom",
        prenom: "Prenom"
    },
    plat: {
        categoriePlatCode: "CategoriePlat",
        description: "Description",
        disponible: "Disponible",
        id: "Id",
        nom: "Nom",
        prix: "Prix",
        restaurantId: "Restaurant",
        restaurantIdCreateur: "RestaurantCreateur"
    },
    promotion: {
        active: "Active",
        dateDebut: "DateDebut",
        dateFin: "DateFin",
        libelle: "Libelle",
        platId: "Plat",
        pourcentageReduction: "PourcentageReduction",
        restaurantId: "Restaurant"
    },
    region: {
        code: "Code",
        libelle: "Libelle",
        nomResponsable: "NomResponsable",
        values: {
            Idf: "Île de France"
        }
    },
    reservation: {
        clientId: "Client",
        commentaire: "Commentaire",
        confirmee: "Confirmee",
        dateReservation: "DateReservation",
        id: "Id",
        nombrePersonnes: "NombrePersonnes",
        restaurantId: "Restaurant",
        tableId: "TableId"
    },
    restaurant: {
        avisClients: "AvisClients",
        menus: "Menus",
        plats: "Plats",
        promotions: "Promotions",
        tableIds: "TableIds",
        telephone: "Telephone"
    },
    restaurantAvecStatistiques: {
        nombrePlats: "NombrePlats",
        nombreTables: "NombreTables",
        tables: "Tables"
    },
    statistiquesRestaurant: {
        chiffreAffaires: "ChiffreAffaires",
        nombreClients: "NombreClients",
        nombreCommandes: "NombreCommandes",
        noteMoyenne: "NoteMoyenne",
        restaurantId: "RestaurantId"
    },
    statutCommande: {
        code: "Code",
        libelle: "Libelle",
        ordre: "Ordre",
        values: {
            Annulee: "Annulée",
            EnAttente: "En attente",
            EnPreparation: "En préparation",
            Prete: "Prête",
            Servie: "Servie"
        }
    },
    table: {
        capacite: "Capacite",
        disponible: "Disponible",
        id: "Id",
        numero: "Numero",
        restaurantId: "RestaurantId"
    },
    typeTerrasse: {
        code: "Code"
    }
};
