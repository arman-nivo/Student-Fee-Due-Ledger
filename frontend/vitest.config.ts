import { defineConfig } from 'vitest/config'

// The unit tests are plain TypeScript, so no React plugin is needed here.
export default defineConfig({
  test: {
    environment: 'jsdom',
    globals: true,
    include: ['src/**/*.test.ts', 'src/**/*.test.tsx'],
  },
})
