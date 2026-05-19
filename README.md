# Global Task App

ASP.NET Core 9 MVC task management app with:

- PostgreSQL as the primary database
- ASP.NET Core Identity authentication
- Multi-language UI (`en`, `ar`, `fr`, `es`)
- Global clock dashboard
- Docker and Docker Compose support

## Local Requirements

- .NET 9 SDK
- Docker Desktop

## Run With Docker (Local Build)

```bash
docker compose up --build -d
```

Services:

- App: `http://localhost:8080`
- PostgreSQL: `localhost:5432`
- pgAdmin: `http://localhost:5050`

Default database credentials:

- Database: `globaldb`
- Username: `admin`
- Password: `ROOT`

pgAdmin credentials:

- Email: `admin@globaltaskapp.local`
- Password: `Admin123!`

## Run Without Docker

Make sure PostgreSQL is running locally on port `5432`, then:

```bash
dotnet build
dotnet run
```

Default local connection string is configured in:

- `appsettings.json`
- `appsettings.Development.json`

## Health Check

The app exposes:

```text
/health
```

Example:

```bash
curl http://localhost:8080/health
```

## Build And Push Docker Image

Replace `YOUR_DOCKERHUB_USERNAME` with your Docker Hub account:

```bash
docker build -t YOUR_DOCKERHUB_USERNAME/globaltaskapp:latest .
docker push YOUR_DOCKERHUB_USERNAME/globaltaskapp:latest
```

## Run Remote Image On Another Machine

Edit `docker-compose.image.yml` and replace:

```text
YOUR_DOCKERHUB_USERNAME/globaltaskapp:latest
```

Then run:

```bash
docker compose -f docker-compose.image.yml up -d
```

The app will be available at:

```text
http://localhost:8080
```

## Notes

- The application applies EF Core migrations automatically on startup.
- Docker image health is validated through the `/health` endpoint.
- HTTPS is intentionally disabled inside the container to keep the image portable. If you need HTTPS in production, put Nginx/Caddy/Traefik in front of the container.
- If Docker Desktop is installed but `docker compose` cannot connect, start Docker Desktop first and wait until the engine finishes booting.
