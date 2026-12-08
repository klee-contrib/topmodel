#!/bin/bash

# Démarre une base PostgreSQL initialisée avec les scripts SQL générés, et attend qu'elle accepte les connexions TCP
# (pendant l'initialisation, le serveur temporaire n'écoute que sur le socket unix).
start_db() {
    wslc run -d --rm --name topmodel-tests-db \
        -p 5962:5432 \
        -e POSTGRES_PASSWORD=demo -e POSTGRES_USER=demo -e POSTGRES_DB=demo \
        -v "$(pwd -W)/output/pg/src:/docker-entrypoint-initdb.d" \
        postgres:latest
    if [ $? -ne 0 ]; then
        echo "Erreur lors du démarrage du conteneur PostgreSQL"
        exit 1
    fi

    for _ in $(seq 1 60); do
        if wslc exec topmodel-tests-db psql -h 127.0.0.1 -U demo -d demo -c "select 1" > /dev/null 2>&1; then
            return
        fi
        sleep 1
    done

    echo "La base PostgreSQL n'est pas prête"
    exit 1
}

stop_db() {
    wslc rm -f topmodel-tests-db > /dev/null 2>&1
}

trap stop_db EXIT

start_db

dotnet run --project ../src/TopModel.ModelGenerator -- --check --file ./tmdgen/database/tmdgen.config --file ./tmdgen/open-api/tmdgen.config -s
# # Vérification que la génération s'est bien passée
if [ $? -ne 0 ]; then
    echo "Erreur lors de la génération TopModel - tmdgen"
    exit 1
fi

# Génération des fichiers TopModel
dotnet run --project ../src/TopModel.Generator -- --check --schema --file ./model/topmodel.config --file ./tmdgen/database/topmodel.config --file ./tmdgen/open-api/topmodel.config -s

# Vérification que la génération s'est bien passée
if [ $? -ne 0 ]; then
    echo "Erreur lors de la génération TopModel - modgen"
    exit 1
fi

cd output/jpa || exit 1
mvn clean test --quiet || echo "Erreur lors des tests JPA"
cd ../../
stop_db

cd output/angular
npm run build

cd ../focus
npm run build

cd ../csharp/src
dotnet build
