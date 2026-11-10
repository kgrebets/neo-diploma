/**
 * Base path of the BuyKo REST API (contract: docs/api.md).
 * Relative on purpose: in development the Angular dev server proxies /api to the .NET API
 * (proxy.conf.json); in production both are served from one origin.
 */
export const API_BASE_URL = '/api/v1';
