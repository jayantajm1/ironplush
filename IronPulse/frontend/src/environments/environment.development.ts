const serverUrl = 'http://localhost:5000';

export const environment = {
  production: false,
  serverUrl,
  apiBaseUrl: `${serverUrl}/api`,
  tokenStorageKey: 'ironpulse_token',
};
