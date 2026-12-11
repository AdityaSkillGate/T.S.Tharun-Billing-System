# Entity-Relationship Diagram (Phase 1)

```mermaid
erDiagram
    TENANTS ||--o{ COMPANIES : owns
    TENANTS ||--o{ BRANCHES : operates
    TENANTS ||--o{ TENANT_SETTINGS : configures
    TENANTS ||--o{ TENANT_MODULES : activates
    TENANTS ||--o{ USERS : employs
    
    COMPANIES ||--o{ BRANCHES : contains
    BRANCHES ||--o{ COUNTERS : houses
    BRANCHES ||--o{ USER_BRANCH_ACCESS : assigns
    
    USERS ||--o{ USER_ROLES : has
    ROLES ||--o{ USER_ROLES : assigned_to
    ROLES ||--o{ ROLE_PERMISSIONS : grants
    PERMISSIONS ||--o{ ROLE_PERMISSIONS : mapped_in
    
    USERS ||--o{ USER_BRANCH_ACCESS : assigned_to
    USERS ||--o{ REFRESH_TOKENS : generates
    USERS ||--o{ USER_SESSIONS : logs

    TENANTS {
        uuid id PK
        string name
        string code UK
        string slug
        int profile_type
        bool is_active
        timestamp created_at
    }

    COMPANIES {
        uuid id PK
        uuid tenant_id FK
        string legal_name
        string trade_name
        string gstin
        string state_code
        string currency
    }

    BRANCHES {
        uuid id PK
        uuid tenant_id FK
        uuid company_id FK
        string branch_code
        string name
        bool is_main_branch
        string invoice_prefix
    }

    COUNTERS {
        uuid id PK
        uuid tenant_id FK
        uuid branch_id FK
        string counter_code
        string name
        int counter_type
        bool is_active
    }

    USERS {
        uuid id PK
        uuid tenant_id FK
        string username UK
        string email UK
        string password_hash
        string full_name
        bool is_super_admin
        bool is_active
    }

    ROLES {
        uuid id PK
        uuid tenant_id FK
        string name
        bool is_system_role
    }

    PERMISSIONS {
        uuid id PK
        string code UK
        string category
        string description
    }
```
