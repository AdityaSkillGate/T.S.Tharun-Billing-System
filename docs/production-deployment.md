# Production Deployment & Go-Live Architecture (Phase 9)

## Overview
Phase 9 delivers the complete production deployment specification, containerization infrastructure, automated backup/restore runbooks, CI/CD pipelines, and initial client onboarding configuration for **TS Tharun Paints**, Sankarankovil, Tamil Nadu.

---

## 1. Container Infrastructure

### Architecture Topology
The platform is orchestrated using Docker Compose (`docker-compose.prod.yml`) with 3 core container services:

```mermaid
flowchart TD
    Client["Client Browsers / Thermal POS Terminals"]
    Nginx["Nginx Reverse Proxy (:80 / :443) (aditya-pos-frontend-prod)"]
    API[".NET 7 Web API (:80) (aditya-pos-api-prod)"]
    DB[("PostgreSQL 16 Alpine (aditya-pos-postgres-prod)")]
    BackupVol["Persistent Volume (/backups & /var/lib/postgresql/data)"]

    Client -->|HTTPS / WSS| Nginx
    Nginx -->|Static Assets (React SPA)| Nginx
    Nginx -->|Proxy Pass /api/v1| API
    Nginx -->|Proxy Pass /swagger| API
    Nginx -->|Proxy Pass /health| API
    API -->|EF Core Npgsql Pool| DB
    DB --> BackupVol
```

### Production Docker Compose (`docker-compose.prod.yml`)
- **PostgreSQL 16 Alpine:**
  - Healthcheck: `pg_isready -U aditya_admin -d aditya_pos_db`
  - Resource limits: 2 CPU cores, 2048 MB memory
  - Log rotation: `json-file` with 20 MB max file size, 5 files retained
  - Named persistent volume: `aditya_pos_postgres_prod_data`
- **ASP.NET Core Web API:**
  - Multi-stage build (`Dockerfile.backend`) on .NET SDK 7.0 and ASP.NET runtime
  - Production environment flags: `ASPNETCORE_ENVIRONMENT=Production`
  - Healthcheck: `curl -f http://localhost:80/health`
  - Resource limits: 2 CPU cores, 1536 MB memory
- **Nginx & React SPA:**
  - Multi-stage build (`src/frontend/Dockerfile`) on Node.js 20 Alpine and Nginx Alpine
  - Pre-compressed Brotli & Gzip static assets
  - Dynamic reverse proxy to backend container with WebSocket upgrade support
  - Resource limits: 1 CPU core, 512 MB memory

---

## 2. Nginx & SSL Configuration

### Nginx Production Server (`src/frontend/nginx.conf`)
- Reverse proxies `/api/` traffic directly to internal API service on port 80.
- Handles Single Page Application (SPA) routing with `try_files $uri $uri/ /index.html`.
- Allows large Excel product imports with `client_max_body_size 50M`.
- Applies defense-in-depth HTTP security headers:
  - `X-Frame-Options: DENY`
  - `X-Content-Type-Options: nosniff`
  - `X-XSS-Protection: 1; mode=block`
  - `Referrer-Policy: strict-origin-when-cross-origin`

### Let's Encrypt SSL / TLS Setup Guide
To configure HTTPS on a Linux VPS (Ubuntu 22.04 / 24.04):
```bash
# 1. Install Certbot
sudo apt update && sudo apt install -y certbot

# 2. Obtain Certificate in standalone mode (before launching compose)
sudo certbot certonly --standalone -d pos.tharunpaints.com -d api.tharunpaints.com

# 3. Mount certificates into nginx service in docker-compose.prod.yml:
#    - /etc/letsencrypt/live/pos.tharunpaints.com/fullchain.pem:/etc/nginx/ssl/fullchain.pem:ro
#    - /etc/letsencrypt/live/pos.tharunpaints.com/privkey.pem:/etc/nginx/ssl/privkey.pem:ro
```

---

## 3. Database Backup & Disaster Recovery

### Automated Daily Backup (`scripts/backup-database.sh`)
Execute automated compressed backups using `pg_dump`:
```bash
./scripts/backup-database.sh
```
- Creates gzip-compressed SQL dumps: `scripts/backups/aditya_pos_backup_YYYYMMDD_HHMMSS.sql.gz`.
- Automatically prunes backup files older than 14 days.
- **Production Cron Configuration:**
  ```bash
  # Run daily at 02:00 AM IST
  0 2 * * * /opt/aditya-pos/scripts/backup-database.sh >> /var/log/aditya-pos-backup.log 2>&1
  ```

### Point-in-Time Restore Utility (`scripts/restore-database.sh`)
Restores the database from any snapshot with confirmation guard:
```bash
./scripts/restore-database.sh ./scripts/backups/aditya_pos_backup_20261118_020000.sql.gz
```

---

## 4. CI/CD Automation (`.github/workflows/ci-cd.yml`)
The automated GitHub Actions workflow executes on every push and pull request to `main` / `master`:
1. **Backend Validation:** Restores dependencies, builds .NET solution in `Release` configuration, and executes all 41 automated tests.
2. **Frontend Validation:** Runs `npm ci` on Node.js 20, runs TypeScript lint checks, and builds production static bundle via Vite.
3. **Container Build Verification:** Builds both Docker container images (`adityapos/backend` and `adityapos/frontend`) without errors.

---

## 5. Client Provisioning: TS Tharun Paints

The `DatabaseSeeder` automatically initializes the complete tenant environment upon first launch:

| Attribute | Details |
| :--- | :--- |
| **Tenant** | TS Tharun Paints (`Code: TSTP`, `Slug: ts-tharun-paints`) |
| **Business Profile** | Paint Retail & Hardware (`ProfileType: PaintRetail`) |
| **GSTIN** | `33AAAAA0000A1Z5` (Tamil Nadu - State Code `33`) |
| **Branch 1 (Main)** | `BR-SKL-01`: Sankarankovil Main Branch (124, Rajapalayam Main Road) |
| **Branch 2** | `BR-SKL-02`: Sankarankovil Tenkasi Road Branch (45, Tenkasi High Road) |
| **Branch 3** | `BR-SRD-01`: Surandai Depot Branch (12, Kamarajar Salai, Surandai) |
| **Billing Counters** | 4 Counters (`CTR-01`, `CTR-02`, `CTR-03`, `CTR-04`) |
| **Tenant Owner** | Username: `tharunadmin` / Password: `TharunOwner@123` |
| **Cashier 1** | Username: `tharuncashier` / Password: `Cashier@123` |
| **Super Admin** | Username: `superadmin` / Password: `AdminPassword@123` |
| **Initial Catalogue** | Asian Paints Royale Luxury Emulsion, Apex Ultima, Tractor Emulsion |
| **Opening Stock** | 50 units/variant (Main Branch), 25 units/variant (Branch 2 & Branch 3) |
