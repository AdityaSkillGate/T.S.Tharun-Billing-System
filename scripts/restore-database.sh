#!/bin/bash
# ==============================================================================
# ADITYA POS ENTERPRISE - DATABASE RESTORE UTILITY
# ==============================================================================
set -e

if [ -z "$1" ]; then
    echo "Usage: $0 <path_to_backup_file.sql.gz>"
    echo "Example: $0 ./scripts/backups/aditya_pos_backup_20261118_120000.sql.gz"
    exit 1
fi

BACKUP_FILE="$1"
CONTAINER_NAME="${PG_CONTAINER:-aditya-pos-postgres-prod}"
DB_NAME="${POSTGRES_DB:-aditya_pos_db}"
DB_USER="${POSTGRES_USER:-aditya_admin}"

if [ ! -f "${BACKUP_FILE}" ]; then
    echo "Error: Backup file '${BACKUP_FILE}' not found!"
    exit 1
fi

echo "=========================================="
echo "WARNING: Restoring database will OVERWRITE all current data!"
echo "Backup File: ${BACKUP_FILE}"
echo "Target DB:   ${DB_NAME}"
echo "=========================================="

read -p "Are you sure you want to proceed with restore? (y/N): " CONFIRM
if [[ "$CONFIRM" =~ ^[Yy]$ ]]; then
    echo "Extracting and restoring database..."
    gunzip -c "${BACKUP_FILE}" | docker exec -i "${CONTAINER_NAME}" psql -U "${DB_USER}" -d "${DB_NAME}"
    echo "Database restoration completed successfully!"
else
    echo "Restore aborted by user."
fi
