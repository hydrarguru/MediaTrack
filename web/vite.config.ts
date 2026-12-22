import adapter from '@sveltejs/adapter-static';
import { sveltekit } from '@sveltejs/kit/vite';
import { svelteTesting } from '@testing-library/svelte/vite';
import { defineConfig } from 'vitest/config';
import app from './package.json' with { type: 'json' };

const api = 'http://localhost:5180';

export default defineConfig({
  plugins: [sveltekit({ adapter: adapter({ fallback: '200.html' }) }), svelteTesting()],
  define: { __APP_VERSION__: JSON.stringify(app.version) },
  server: { proxy: { '/api': api, '/health': api } },
  test: { environment: 'jsdom', setupFiles: ['src/test/setup.ts'], include: ['src/**/*.test.ts'] },
});
