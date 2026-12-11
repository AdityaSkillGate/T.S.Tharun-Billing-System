# Production Deployment Checklist & Operations Guide

**Project:** Centralized Multi-Company Billing & Business Management ERP  
**Companies Covered:**
- T.S. Tharun Paints (`GSTIN: 33EXLPS0720R1ZW`)
- UniTech Construction Chemicals (`GSTIN: 33EXLPS0720R2ZV`)  
**Branches:** `TSTP-SKL`, `TSTP-VLG`, `UT-MDU`, `UT-TNV`, `UT-SKL`  
**Revision:** Phase 12 Final Release

---

## 1. Pre-Deployment Configuration Audit

| Verification Item | Requirement | Production Value / Instruction | Verified |
|---|---|---|:---:|
| **Environment Mode** | ASPNETCORE_ENVIRONMENT | Set strictly to `Production` in Docker/host environment. Disables detailed EF debugging and Swagger in public routes. | [ ] |
| **Connection String** | PostgreSQL 16 | Use dedicated production database user (`aditya_admin` or application-specific role) with SSL enabled (`SSL Mode=Require`). | [ ] |
| **JWT Secret Key** | Cryptographic strength | Minimum 256-bit (32 bytes) random secret key stored in environment variable `JWT_SECRET_KEY`. Never hardcoded in appsettings. | [ ] |
| **Token Expiry** | Session lifecycle | Access Token: 60 minutes; Refresh Token: 7 days. Automatic rotation on reuse. | [ ] |
| **Port Mapping** | Web entry points | API exposed internally on port 80/5000; Nginx/Reverse Proxy terminates external ports 80/443. | [ ] |

---

## 2. Security & Network Hardening

### 2.1 HTTPS Enforcement & SSL Termination
- Terminate TLS/SSL at the reverse proxy (Nginx, Traefik, or Cloudflare).
- Enable HSTS header: `Strict-Transport-Security: max-age=31536000; includeSubDomains; preload`.
- Auto-redirect all insecure HTTP traffic to HTTPS (301 Permanent Redirect).
- Configure TLS 1.2 and TLS 1.3 only; disable deprecated SSLv3, TLS 1.0, and TLS 1.1 ciphers.

### 2.2 CORS Policy
- Production CORS origin whitelist configured in `appsettings.Production.json` under `Cors:AllowedOrigins`:
  ```json
  "Cors": {
    "AllowedOrigins": [
      "https://erp.adityapaints.com",
      "https://pos.adityapaints.com"
    ]
  }
  ```
- Reject wildcard `*` with credentials (`AllowAnyOrigin()` must NEVER be combined with `AllowCredentials()`).

### 2.3 Rate Limiting & Brute-Force Protection
- ASP.NET Core IP rate limiter active on `/api/v1/auth/login` (5 attempts per minute per IP).
- Sliding token revocation on concurrent administrative logins.

---

## 3. Database Migration & Schema Verification

### 3.1 Migration Execution Plan
1. **Freeze System Transactions:** Temporarily set application to maintenance mode or stop worker containers during schema updates.
2. **Execute Full Pre-Migration Snapshot:**
   ```bash
   ./scripts/backup-database.sh
   ```
3. **Apply EF Core Migrations:**
   ```bash
   dotnet ef database update --project AdityaPos.Infrastructure --startup-project AdityaPos.Api --connection "Host=postgres;Port=5432;Database=aditya_pos_db;Username=aditya_admin;Password=..."
   ```
4. **Verify Schema Invariants:**
   - Confirm company isolation indices (`IX_Sales_TenantId_CompanyId_InvoiceNumber`).
   - Confirm sequence tracking table integrity (`BranchStock`, `StockTransactions`).

---

## 4. Docker Compose Production Deployment

### 4.1 Production Stack Launch
The stack is orchestrated using `docker-compose.prod.yml`:
```bash
docker compose -f docker-compose.prod.yml --env-file .env.production up -d --build
```

### 4.2 Resource Allocation & Limits
- **PostgreSQL 16:** Max 2.0 CPUs, 2048 MB RAM, dedicated volume `postgres_prod_data`.
- **Backend API (.NET 10 LTS):** Max 2.0 CPUs, 1536 MB RAM, healthcheck at `/health`.
- **Frontend SPA (Nginx / Vite):** Max 1.0 CPU, 512 MB RAM, gzip enabled.

### 4.3 Container Health Checks
```bash
docker ps --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}"
```
Ensure all containers show `(healthy)` status.

---

## 5. Automated Backup & Disaster Recovery

### 5.1 Daily Scheduled Backups (Cron Job)
Add to host crontab (`crontab -e`):
```cron
0 2 * * * /bin/bash /opt/aditya-pos/scripts/backup-database.sh >> /var/log/aditya-pos-backup.log 2>&1
```

### 5.2 Off-Site Replication
- Sync `./scripts/backups/` directory nightly to encrypted cloud storage (AWS S3 Glacier or Google Cloud Storage Coldline) using `rclone` or AWS CLI.

### 5.3 Test Restore Verification
Perform a drill every quarter on a staging instance:
```bash
./scripts/restore-database.sh ./scripts/backups/aditya_pos_backup_YYYYMMDD_HHMMSS.sql.gz
```

---

## 6. Rollback & Emergency Recovery Protocol

In the event of a catastrophic deployment failure or data corruption:

1. **Stop Application Containers Immediately:**
   ```bash
   docker compose -f docker-compose.prod.yml stop backend frontend
   ```
2. **Restore Database from Pre-Deployment Backup:**
   ```bash
   ./scripts/restore-database.sh ./scripts/backups/pre_deployment_snapshot.sql.gz
   ```
3. **Revert Docker Images to Previous Stable Git Tag:**
   ```bash
   git checkout <PREVIOUS_STABLE_TAG>
   docker compose -f docker-compose.prod.yml up -d --build
   ```
4. **Run Smoke Tests & Verification:**
   - Verify login with proprietor credentials.
   - Test read access to latest customer statements and stock balances.
   - Run financial reconciliation report to verify zero ledger discrepancies.
