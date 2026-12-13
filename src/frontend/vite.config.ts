import { defineConfig } from 'vite';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

// Porta da API local; padrão 5001. Permite rodar uma API Test paralela sem parar a API Dev.
const apiPort = /^\d{4,5}$/.test(process.env.RECONEXAO_API_PORT ?? '') ? process.env.RECONEXAO_API_PORT : '5001';

export default defineConfig(({ command }) => ({
  server: command === 'serve' ? {
    https: {
      cert: readFileSync(fileURLToPath(new URL('../../local-data/https.pem', import.meta.url))),
      key: readFileSync(fileURLToPath(new URL('../../local-data/https.key', import.meta.url))),
    },
    proxy: { '/api': {
      target: `https://localhost:${apiPort}`, secure: true,
      ca: readFileSync(fileURLToPath(new URL('../../local-data/https.pem', import.meta.url)), 'utf8'),
    } },
  } : undefined,
}));
