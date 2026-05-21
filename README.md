# Andrómeda Teatro — Docker Compose

## Estructura de archivos

```
andromeda/
├── docker-compose.yml          # orquestación completa
├── .env.example                # plantilla de variables (copiar como .env)
├── .env                        # NO subir al repo — gitignore
│
├── nginx/
│   ├── nginx.conf              # config principal
│   ├── conf.d/
│   │   └── andromeda.conf      # routing + bloqueo /mail/*
│   └── certs/                  # certificados TLS (Let's Encrypt)
│       ├── fullchain.pem
│       └── privkey.pem
│
├── backend-aspnet/             # proyecto ASP.NET Core
│   └── Dockerfile
│
├── backend-laravel/            # proyecto Laravel
│   └── Dockerfile
│
└── postgres/
    └── init/                   # scripts SQL iniciales (opcional)
```

## Redes Docker

```
public_net   → Nginx ↔ mundo exterior
internal_net → todos los servicios, sin salida a internet
               (internal: true en docker-compose.yml)
```

Solo Nginx tiene un pie en `public_net`. Los demás servicios
(ASP.NET, Laravel, PostgreSQL, Redis, MinIO) solo existen
en `internal_net` — no tienen puertos expuestos al host.

## Flujo de autenticación interna

```
ASP.NET → POST http://laravel:8000/mail/*
          Header: X-Internal-Token: <INTERNAL_SECRET>

Laravel → InternalRequestMiddleware
          valida hash_equals(config secret, header)
          403 si no coincide
```

Nginx bloquea /mail/* desde el exterior con `deny all`.
La llamada de ASP.NET va directo por la red interna de Docker,
sin pasar por Nginx.

## Deploy en VPS

### 1. Clonar y configurar

```bash
git clone https://github.com/tu-org/andromeda.git
cd andromeda
cp .env.example .env
nano .env   # rellenar todos los valores
```

### 2. Generar secrets

```bash
# INTERNAL_SECRET
openssl rand -hex 32

# REDIS_PASSWORD
openssl rand -hex 32

# JWT_SECRET
openssl rand -hex 64

# LARAVEL_APP_KEY (dentro del contenedor o local con PHP)
php artisan key:generate --show
```

### 3. Certificados TLS (Let's Encrypt)

```bash
apt install certbot
certbot certonly --standalone -d andromeda.andrescortes.dev \
  -d admin.andromeda.andrescortes.dev \
  -d tickets.andromeda.andrescortes.dev \
  -d access.andromeda.andrescortes.dev

cp /etc/letsencrypt/live/andromeda.andrescortes.dev/fullchain.pem nginx/certs/
cp /etc/letsencrypt/live/andromeda.andrescortes.dev/privkey.pem  nginx/certs/
```

### 4. Levantar

```bash
docker compose up -d --build

# Ver logs
docker compose logs -f aspnet
docker compose logs -f laravel
docker compose logs -f nginx
```

### 5. Migraciones

```bash
# EF Core (ASP.NET es dueño del schema)
docker compose exec aspnet dotnet ef database update

# Laravel no corre migraciones propias sobre las tablas compartidas
# Solo puede tener migraciones para sus tablas exclusivas (jobs, email_logs)
docker compose exec laravel php artisan migrate
```

## Healthchecks

| Servicio    | Endpoint                              |
|-------------|---------------------------------------|
| ASP.NET     | http://localhost:5000/health          |
| Laravel     | http://localhost:8000/up              |
| PostgreSQL  | pg_isready                            |
| Redis       | redis-cli ping                        |
| MinIO       | http://localhost:9000/minio/health/live|

## Renovación automática de certificados

```bash
# Agregar al crontab del servidor
0 3 * * * certbot renew --quiet && \
  cp /etc/letsencrypt/live/andromeda.andrescortes.dev/*.pem \
     /ruta/andromeda/nginx/certs/ && \
  docker compose -f /ruta/andromeda/docker-compose.yml \
     exec nginx nginx -s reload
```
