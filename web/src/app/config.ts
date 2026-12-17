/**
 * Where the API lives is decided at deploy time, not at build time: `config.js`
 * is a plain file next to `index.html`, written by `scripts/write-config.mjs`
 * before the build, so the same build can point at staging or production.
 */
export interface AppConfig {
  apiBaseUrl?: string;
}

declare global {
  interface Window {
    __ROOMBOOKING_CONFIG__?: AppConfig;
  }
}

const fallback = 'http://localhost:5000';

export const apiBaseUrl: string = (window.__ROOMBOOKING_CONFIG__?.apiBaseUrl ?? fallback).replace(/\/+$/, '');
