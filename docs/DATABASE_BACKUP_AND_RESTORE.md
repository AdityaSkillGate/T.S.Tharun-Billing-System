# Database Backup & Disaster Recovery Guide

## 1. Overview & Objectives

This document establishes the production backup, integrity verification, and non-destructive disaster recovery procedures for the **Centralized Multi-Company Billing & Business Management ERP** (`aditya_pos_db`).

### Target Environment
- **Database Engine:** PostgreSQL 16
- **Database Name:** `aditya_pos_db`
- **Port:** `5432`
- **Covered Legal Businesses:**
  - **T.S. Tharun Paints** (GSTIN: `33EXLPS0720R1ZW`)
  - **UniTech Construction Chemicals** (GSTIN: `33EXLPS0720R2ZV`)
- **Five Physical Branches:** `TSTP-SKL`, `TSTP-VLG`, `UT-MDU`, `UT-TNV`, `UT-SKL`

---

## 2. Backup Strategy

| Tier | Frequency | Format | Retention | Storage Target |
| :--- | :--- | :--- | :--- | :--- |
| **Daily Full** | Every 24 hours (02:00 IST) | PostgreSQL Custom (`-Fc`) | 30 Days | Encrypted Cold Storage / S3 / GCS |
| **Pre-Migration / Release** | Prior to any migration/phase release | Custom (`-Fc`) & SQL (`-Fp`) | Permanent | Release Archive |
| **Monthly Archive** | End of Month (after reconciliation) | Custom (`-Fc`) | 7 Years (Statutory Tax Compliance) | Immutable Write-Once Storage |

---

## 3. Automated Backup Procedures

### 3.1 Custom Format Dump (Recommended for Production)
The PostgreSQL custom format (`-Fc`) is compressed, tamper-evident, and enables selective table restoration with parallel execution.

#### Linux / Docker Execution:
```bash
#!/bin/bash
set -euo pipefail

BACKUP_DIR="/var/backups/aditya_pos"
TIMESTAMP=$(date +"%Y%m%d_%H%M%S")
BACKUP_FILE="${BACKUP_DIR}/aditya_pos_db_${TIMESTAMP}.dump"

mkdir -p "${BACKUP_DIR}"

export PGPASSWORD="${DB_PASSWORD}"
pg_dump -h "${DB_HOST:-localhost}" \
        -p "${DB_PORT:-5432}" \
        -U "${DB_USER:-postgres}" \
        -d "${DB_NAME:-aditya_pos_db}" \
        -Fc \
        -v \
        -f "${BACKUP_FILE}"

echo "Backup completed: ${BACKUP_FILE}"
```

#### Windows PowerShell Execution:
```powershell
$BackupDir = "C:\Users\hp\Downloads\Aditya-POS\backups"
$Timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$BackupFile = "$BackupDir\aditya_pos_db_$Timestamp.dump"

if (!(Test-Path $BackupDir)) {
    New-Item -ItemType Directory -Path $BackupDir -Force
}

$env:PGPASSWORD = "postgrespassword"
& "C:\Program Files\PostgreSQL\16\bin\pg_dump.exe" `
    -h localhost `
    -p 5432 `
    -U postgres `
    -d aditya_pos_db `
    -Fc `
    -v `
    -f $BackupFile

Write-Output "Custom dump created: $BackupFile"
```

---

## 4. Backup Verification & Integrity Validation

Never assume a backup is functional without verifying its Table of Contents (TOC) and catalog integrity.

### 4.1 TOC Verification (Zero-impact check)
To verify that a backup file is not truncated or corrupted without touching any live database:

```bash
pg_restore --list /path/to/aditya_pos_db_YYYYMMDD_HHMMSS.dump > /dev/null
echo "Exit Code: $? (0 indicates clean readable archive)"
```

### 4.2 Non-Destructive Restore Drill (Staging Verification)
Periodically test database restoration by creating a scratch verification database:

```bash
# 1. Create a temporary scratch drill database
createdb -h localhost -p 5432 -U postgres aditya_pos_db_drill

# 2. Restore into drill database
pg_restore -h localhost -p 5432 -U postgres \
           -d aditya_pos_db_drill \
           -v \
           --clean --if-exists \
           /path/to/backup.dump

# 3. Execute integrity verification queries
psql -h localhost -p 5432 -U postgres -d aditya_pos_db_drill -c "
SELECT 'Companies' AS Entity, COUNT(*) FROM \"Companies\"
UNION ALL
SELECT 'Branches', COUNT(*) FROM \"Branches\"
UNION ALL
SELECT 'Sales', COUNT(*) FROM \"Sales\"
UNION ALL
SELECT 'GL Accounts', COUNT(*) FROM \"GeneralLedgerAccounts\"
UNION ALL
SELECT 'Bank Accounts', COUNT(*) FROM \"BankAccounts\";
"

# 4. Clean up drill database
dropdb -h localhost -p 5432 -U postgres aditya_pos_db_drill
```

---

## 5. Disaster Recovery Runbook

In the event of database failure or corrupted state:

1. **Notify Stakeholders & Pause Ingestion:**
   Set maintenance mode or stop the backend Web API container:
   ```bash
   docker compose stop backend
   ```

2. **Snapshot Existing State (Forensic Archive):**
   ```bash
   pg_dump -h localhost -p 5432 -U postgres -d aditya_pos_db -Fc -f emergency_forensic_$(date +%s).dump || true
   ```

3. **Restore from Last Known Good Backup:**
   ```bash
   # Terminate any lingering connections
   psql -h localhost -p 5432 -U postgres -c "
   SELECT pg_terminate_backend(pid) 
   FROM pg_stat_activity 
   WHERE datname = 'aditya_pos_db' AND pid <> pg_backend_pid();"

   # Drop and recreate clean database
   dropdb -h localhost -p 5432 -U postgres aditya_pos_db
   createdb -h localhost -p 5432 -U postgres aditya_pos_db

   # Restore custom dump
   pg_restore -h localhost -p 5432 -U postgres -d aditya_pos_db -v /var/backups/target_backup.dump
   ```

4. **Verify Entity & Financial Integrity:**
   Ensure company separation between TSTP (`33EXLPS0720R1ZW`) and UniTech (`33EXLPS0720R2ZV`), verify branch stocks, and confirm General Ledger balances.

5. **Resume Application Services:**
   ```bash
   docker compose up -d backend
   ```
