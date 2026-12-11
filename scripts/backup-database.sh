#!/bin/bash
# ==============================================================================
# ADITYA POS ENTERPRISE - AUTOMATED DATABASE BACKUP SCRIPT
# ==============================================================================
set -e

BACKUP_DIR="${BACKUP_DIR:-./scripts/backups}"
TIMESTAMP=$(date +"%Y%m%d_%H%M%S")
BACKUP_FILE="${BACKUP_DIR}/aditya_pos_backup_${TIMESTAMP}.sql.gz"
CONTAINER_NAME="${PG_CONTAINER:-aditya-pos-postgres-prod}"
DB_NAME="${POSTGRES_DB:-aditya_pos_db}"
DB_USER="${POSTGRES_USER:-aditya_admin}"

mkdir -p "${BACKUP_DIR}"

echo "=========================================="
echo "Starting Aditya POS Database Backup: ${TIMESTAMP}"
echo "Container: ${CONTAINER_NAME}"
echo "Database:  ${DB_NAME}"
echo "Target:    ${BACKUP_FILE}"
echo "=========================================="

# Execute pg_dump inside container and pipe through gzip
docker exec -t "${CONTAINER_NAME}" pg_dump -U "${DB_USER}" -d "${DB_NAME}" --clean --if-exists | gzip > "${BACKUP_FILE}"

echo "Backup completed successfully! Size: $(du -h "${BACKUP_FILE}" | cut -f1)"

# Retain only last 14 daily backups
find "${BACKUP_DIR}" -name "aditya_pos_backup_*.sql.gz" -type f -mtime +14 -exec rm -f {} \;
echo "Pruned backups older than 14 days."
