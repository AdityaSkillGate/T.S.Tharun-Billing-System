import axios from 'axios';

// Create Axios instance without hardcoded relative baseURL that interferes with leading slashes
const api = axios.create({
  headers: {
    'Content-Type': 'application/json',
  },
});

api.interceptors.request.use((config) => {
  // Normalize URL to always prefix with /api/v1 if not an absolute HTTP URL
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

      config.url = `/api/v1${cleanUrl}`;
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
