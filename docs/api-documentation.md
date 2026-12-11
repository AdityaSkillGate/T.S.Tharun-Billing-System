# Aditya POS API Reference (Phase 1)

## Base URL
`/api/v1`

## Authentication
Bearer JWT token required in the `Authorization` header for protected endpoints:
`Authorization: Bearer <access_token>`

---

### 1. Authentication Endpoints

#### `POST /api/v1/auth/login`
Authenticates a user and returns JWT access & refresh tokens.
- **Request Body:**
  ```json
  {
    "usernameOrEmail": "tharunadmin",
    "password": "TharunOwner@123"
  }
  ```
- **Response (200 OK):**
  ```json
  {
    "accessToken": "eyJhbGciOi...",
    "refreshToken": "...",
    "expiresAt": "2026-11-17T18:00:00Z",
    "user": {
      "id": "...",
      "tenantId": "...",
      "tenantName": "TS Tharun Paints",
      "username": "tharunadmin",
      "fullName": "Tharun - TS Tharun Paints Owner",
      "isSuperAdmin": false,
      "roles": ["Tenant Owner"],
      "permissions": ["pos.billing", "inventory.manage", "..."],
      "branches": [
        {
          "branchId": "...",
          "branchName": "Sankarankovil Main Branch",
          "branchCode": "BR-SKL-01",
          "isDefault": true
        }
      ]
    }
  }
  ```

#### `GET /api/v1/auth/me`
Returns current authenticated user details.

---

### 2. Tenant Management (Super Admin)

#### `GET /api/v1/tenants`
Lists all onboarded business tenants with branch counts.

#### `POST /api/v1/tenants`
Provisions a new tenant along with company, main branch, POS counter, and tenant administrator account.
- **Request Body:**
  ```json
  {
    "name": "Apex Hardware & Electricals",
    "code": "APEX",
    "profileType": 4,
    "contactEmail": "contact@apex.com",
    "contactPhone": "+91 9988776655",
    "adminFullName": "Apex Admin",
    "adminUsername": "apexadmin",
    "adminEmail": "admin@apex.com",
    "adminPassword": "Password@123"
  }
  ```

---

### 3. Organization Endpoints

#### `GET /api/v1/companies`
Lists company legal entities for the active tenant.

#### `GET /api/v1/branches`
Lists branch locations for the active tenant.

#### `POST /api/v1/branches`
Creates a new branch for the tenant.

#### `GET /api/v1/counters?branchId={guid}`
Lists POS billing counters for a branch.

#### `POST /api/v1/counters`
Creates a new POS billing counter station.

---

### 4. Health Check
- `GET /health` or `GET /api/v1/health`
  Returns service status, timestamp, and database connectivity.
