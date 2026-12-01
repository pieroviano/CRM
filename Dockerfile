# PostgreSQL for the CRM app and its integration tests.
# On first start (empty data directory) the entrypoint creates crm_db and runs
# SetUpCrmDb.sql in it: tables, trigger, crm_users group, crm_user and seed data.
#
#   docker build -t crm-db .
#   docker run -d --name crm-db -e POSTGRES_PASSWORD=<superuser password> -p 5432:5432 crm-db
FROM postgres:19

ENV POSTGRES_DB=crm_db

COPY SetUpCrmDb.sql /docker-entrypoint-initdb.d/01-SetUpCrmDb.sql

# The entrypoint's temporary init server listens on the Unix socket only, so a TCP
# check reports healthy only once initialization has finished.
HEALTHCHECK --interval=5s --timeout=3s --start-period=10s --retries=5 \
    CMD pg_isready -h 127.0.0.1 -U crm_user -d crm_db || exit 1
