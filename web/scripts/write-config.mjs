// Writes the two files the deployed site needs, from environment variables:
//
//   public/config.js    which API this build talks to (API_BASE_URL)
//   public/version.json which commit this build came from (RENDER_GIT_COMMIT)
//
// Render runs this before `ng build` (see the build command in render.yaml), and
// sets RENDER_GIT_COMMIT itself. Locally, with neither variable set, the output
// points at http://localhost:5000 and says "local", which is what you want while
// developing.

import { writeFileSync } from 'node:fs';

const rawApiUrl = process.env.API_BASE_URL ?? 'http://localhost:5000';

// Render's blueprint can hand over a bare hostname (roombooking-api.onrender.com),
// so add the scheme when it is missing. A URL always wins as written.
const apiBaseUrl = rawApiUrl.includes('://') ? rawApiUrl : `https://${rawApiUrl}`;

const commit = process.env.RENDER_GIT_COMMIT ?? 'local';

const config = `window.__ROOMBOOKING_CONFIG__ = ${JSON.stringify({ apiBaseUrl }, null, 2)};\n`;
writeFileSync('public/config.js', config, 'utf8');
writeFileSync('public/version.json', `${JSON.stringify({ commit })}\n`, 'utf8');

console.log(`config.js     -> ${apiBaseUrl}`);
console.log(`version.json  -> ${commit}`);
