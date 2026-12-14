import axios from 'axios';

function normalizeApiRoot(rawValue?: string): string {
  const trimmed = (rawValue || '').trim().replace(/\/+$/, '');
  if (!trimmed) {
    return '';
  }

  // If deployed env var omitted scheme (e.g. "my-api.onrender.com"), default to HTTPS instead of making a relative URL
  if (!trimmed.startsWith('/') && !/^https?:\/\//i.test(trimmed)) {
    return `https://${trimmed}`;
  }

  return trimmed;
}

const normalizedConfiguredBase = normalizeApiRoot(import.meta.env.VITE_API_BASE_URL);
const rawApiBase = normalizedConfiguredBase || '/api/v1';
const apiBasePrefix = rawApiBase.endsWith('/api/v1') ? rawApiBase : `${rawApiBase}/api/v1`;

// 10-minute keep-alive interval (safely below Render free tier's 15-minute sleep threshold)
export const KEEP_ALIVE_INTERVAL_MS = 10 * 60 * 1000;

export function getHealthEndpointUrl(): string {
  if (!normalizedConfiguredBase) {
    return '/health';
  }

  const rootBase = normalizedConfiguredBase.endsWith('/api/v1')
    ? normalizedConfiguredBase.slice(0, -'/api/v1'.length)
    : normalizedConfiguredBase;

  return `${rootBase}/health`;
}

export async function pingBackendHealth(): Promise<void> {
  try {
    await fetch(getHealthEndpointUrl(), {
      method: 'GET',
      cache: 'no-store',
    });
  } catch {
    // Silent background keep-alive; transient wake-up/network errors should not disrupt POS operators
  }
}

// Create Axios instance supporting both local Vite proxy (/api/v1) and remote Render origin (VITE_API_BASE_URL)
const api = axios.create({
  headers: {
    'Content-Type': 'application/json',
  },
});

api.interceptors.request.use((config) => {
  if (config.url) {
    if (!config.url.startsWith('http://') && !config.url.startsWith('https://')) {
      let cleanUrl = config.url;

      // Strip any existing /api/v1 or api/v1 to avoid duplicate prefixes
      if (cleanUrl.startsWith('/api/v1')) {
        cleanUrl = cleanUrl.substring(7);
      } else if (cleanUrl.startsWith('api/v1')) {
        cleanUrl = cleanUrl.substring(6);
      }

      // Ensure single leading slash
      if (!cleanUrl.startsWith('/')) {
        cleanUrl = `/${cleanUrl}`;
      }

      config.url = `${apiBasePrefix}${cleanUrl}`;
    }
  }

  const token = localStorage.getItem('aditya_pos_token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  const selectedTenantId = localStorage.getItem('aditya_selected_tenant_id');
  if (selectedTenantId) {
    config.headers['X-Tenant-ID'] = selectedTenantId;
  }

  return config;
});

api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('aditya_pos_token');
      localStorage.removeItem('aditya_pos_user');
      if (window.location.pathname !== '/login') {
        window.location.href = '/login';
      }
    }
    return Promise.reject(error);
  }
);

export default api;
