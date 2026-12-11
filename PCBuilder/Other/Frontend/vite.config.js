
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import { resolve } from 'node:path'

export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      react: resolve(import.meta.dirname, 'node_modules/react'),
      'react-dom': resolve(import.meta.dirname, 'node_modules/react-dom'),
      'react-router-dom': resolve(import.meta.dirname, 'node_modules/react-router-dom'),
      'reactjs-popup': resolve(import.meta.dirname, 'node_modules/reactjs-popup')
    }
  },
  server: {
    port: 5173,
    strictPort: true,
    fs: {
      allow: [resolve(import.meta.dirname, '../..')]
    },
    proxy: {
      '/api': {
        target: 'http://localhost:5197',
        changeOrigin: true
      }
    }
  },
  build: {
    outDir: resolve(import.meta.dirname, '../wwwroot/app'),
    emptyOutDir: true,
    rollupOptions: {
      output: {
        entryFileNames: 'assets/[name].js',
        chunkFileNames: 'assets/[name].js',
        assetFileNames: 'assets/[name][extname]'
      }
    }
  }
})

