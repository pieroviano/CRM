# Setting up the environment with Docker

The CRM app and its integration tests need a PostgreSQL database named `crm_db`. The tables, sample data and the `crm_user` login come from `SetUpCrmDb.sql`. The `Dockerfile` in the repository root builds a PostgreSQL image, `crm-db`, that sets all of this up the first time a container starts, so there is no manual SQL to run.

## Prerequisites

- **Docker Desktop** with Linux containers (on Windows, the WSL 2 backend).
- **.NET 10 SDK or later** to build the app and the tests. Both target `net10.0-windows`, so they build and run on Windows only.
- **Port 5432 free** on your machine. See [Port 5432 is already in use](#port-5432-is-already-in-use).

## What the image does

| Item | Value |
|---|---|
| Base image | `postgres:19` |
| Database | `crm_db` (set through `POSTGRES_DB`) |
| Setup script | `SetUpCrmDb.sql`, copied to `/docker-entrypoint-initdb.d/01-SetUpCrmDb.sql` |
| Created by the script | tables `customers`, `contact_persons` and `notes`; the `main_contact` trigger; the `crm_users` group; the `crm_user` login (password `123`); 3 sample customers and 4 contact persons |
| Superuser | `postgres`, with the password you pass in `POSTGRES_PASSWORD` when the container starts (it is not stored in the image) |
| Health check | `pg_isready` over TCP. The container reports `healthy` only after the setup script has finished. |
| Data directory | `/var/lib/postgresql` (mount a volume there to keep data) |

**The setup script runs only when the data directory is empty**, meaning on a container's first start or with a new, empty volume. Restarting a container, or reusing a volume that already holds data, does not run it again. See [Resetting the database](#resetting-the-database).

`.dockerignore` keeps everything except `SetUpCrmDb.sql` out of the build context, so `bin`, `obj` and `packages` are not sent to Docker.

## 1. Build the image

From the repository root:

```powershell
docker build -t crm-db .
```

Rebuild the image whenever you change `SetUpCrmDb.sql`. A rebuilt image affects only containers that start with an empty data directory.

## 2. Start a container

### Option A: `docker run`

```powershell
docker run -d --name crm-db `
  -e POSTGRES_PASSWORD=<superuser password> `
  -p 5432:5432 `
  -v crm-db-data:/var/lib/postgresql `
  crm-db
```

- `POSTGRES_PASSWORD` is required, and the container will not start without it. It sets the password of the `postgres` superuser, not of `crm_user`.
- `-v crm-db-data:/var/lib/postgresql` keeps the data in a named volume, so it survives `docker rm`. Leave it out for a throwaway database.
- In Bash, use `\` instead of the PowerShell backtick to continue lines.

### Option B: Docker Compose

Save this as, for example, `compose.crm-db.yaml` in the repository root:

```yaml
services:
  crm-db:
    build: .
    image: crm-db
    environment:
      POSTGRES_PASSWORD: <superuser password>
    ports:
      - "5432:5432"
    volumes:
      - crm-db-data:/var/lib/postgresql

volumes:
  crm-db-data:
```

```powershell
docker compose -f compose.crm-db.yaml up -d --build --wait
```

`--build` builds the image if it is missing or out of date, and `--wait` returns once the container is healthy.

> The `compose.yaml` already in the repository starts a plain `postgres:latest` container named `postgres`. That container has **no** `crm_db` and no `crm_user`, so the app and the tests cannot use it as it is. Also, Compose turns `$$` into a single `$`, so the password `Pa$$w0rd` in that file is really `Pa$w0rd`.

## 3. Wait until it is ready and check it

The first start takes a few seconds while the setup script runs. Wait for `healthy`:

```powershell
docker inspect -f '{{.State.Health.Status}}' crm-db
```

Then check the sample data as `crm_user`:

```powershell
docker exec crm-db psql -U crm_user -d crm_db -c "SELECT cid, company FROM customers ORDER BY cid;"
```

You should see three customers: Smoothies Gmbh, StartUp Coffee, Inc. and El Sabor del Cacao S.L. If something went wrong, `docker logs crm-db` shows the output of the setup script.

With Compose, use the service name: `docker compose -f compose.crm-db.yaml exec crm-db psql -U crm_user -d crm_db -c "..."`.

## 4. Configure the app

`CRM/Config.xml` is copied to the build output folder, and the app reads it from the **current working directory**. Its defaults already match the container:

```xml
<connectionString>
  <server>localhost</server>
  <databaseName>crm_db</databaseName>
  <user>crm_user</user>
  <password>123</password>
</connectionString>
<pathCustomerFolders>C:\Temp\Customers</pathCustomerFolders>
```

The folder in `pathCustomerFolders` holds the note attachments and **must exist**. If it is missing, the app and the test run show a message and exit. Create it once:

```powershell
New-Item -ItemType Directory -Force C:\Temp\Customers
```

## 5. Build and run the tests

```powershell
dotnet build CRM.sln
cd CRMTests\bin\Debug\net10.0-windows
.\CRMTests.exe
```

The tests are integration tests that read and write the real `crm_db`. They insert and then delete fixture rows with id/cid `9999`.

- `dotnet test` does not work here: the .NET 10+ SDK refuses VSTest mode for xunit.v3 projects. Run the test executable instead.
- Start it from its output folder so that it finds `Config.xml`.
- To run a single test class, add `-class "CRM.Windows.FrmNote.Tests.FrmNoteVMTests"`.

To run the app, start `CRM\bin\Debug\net10.0-windows\CRM.exe` from its output folder. Build with `-c Release` to get table filtering; it is compiled out of Debug builds.

## Day-to-day commands

| Task | `docker run` setup | Compose setup |
|---|---|---|
| Stop | `docker stop crm-db` | `docker compose -f compose.crm-db.yaml stop` |
| Start again (data kept) | `docker start crm-db` | `docker compose -f compose.crm-db.yaml start` |
| Logs | `docker logs crm-db` | `docker compose -f compose.crm-db.yaml logs` |
| psql shell | `docker exec -it crm-db psql -U crm_user -d crm_db` | `docker compose -f compose.crm-db.yaml exec crm-db psql -U crm_user -d crm_db` |

## Resetting the database

To start again from a fresh `SetUpCrmDb.sql` state, remove the container **and** its volume, then start a new container:

```powershell
# docker run setup
docker rm -f crm-db
docker volume rm crm-db-data

# Compose setup
docker compose -f compose.crm-db.yaml down -v
```

If you changed `SetUpCrmDb.sql`, rebuild the image (`docker build -t crm-db .`, or `--build` with Compose) before starting the new container.

## Troubleshooting

### Port 5432 is already in use

Another PostgreSQL server, such as the `postgres` container from `compose.yaml`, already holds the port. Find it and stop it:

```powershell
docker ps --filter "publish=5432"
docker stop <container name>
```

### The container never becomes healthy

Run `docker logs crm-db`. An `ERROR` from `SetUpCrmDb.sql` stops the setup, and the container exits. Fix the script, rebuild the image, then remove the container and its volume and start again.

### Tests fail with connection or authentication errors

- Check that the container is `healthy` and publishes port 5432 (`docker ps`).
- Check that `Config.xml` in the test output folder (`CRMTests\bin\Debug\net10.0-windows`) has the values shown above.
- If you started the container with an existing volume, the setup script did not run, and the volume may hold a different database. Reset as described above.

## Security note

`crm_user` / `123` and the sample data are for local development only. Don't expose this container beyond your machine, and choose your own `POSTGRES_PASSWORD`.
