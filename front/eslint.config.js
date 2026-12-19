import js from '@eslint/js'
import eslintConfigPrettier from 'eslint-config-prettier/flat'
import boundaries from 'eslint-plugin-boundaries'
import globals from 'globals'
import reactHooks from 'eslint-plugin-react-hooks'
import reactRefresh from 'eslint-plugin-react-refresh'
import simpleImportSort from 'eslint-plugin-simple-import-sort'
import tseslint from 'typescript-eslint'
import { defineConfig, globalIgnores } from 'eslint/config'

/** @type {import('eslint-plugin-simple-import-sort').Options} */
const importSortGroups = [
  ['^\\u0000'],
  ['^node:'],
  ['^@?\\w'],
  ['^@/'],
  ['^\\.\\.(?!/?$)', '^\\.\\./?$'],
  ['^\\./(?=.*/)(?!/?$)', '^\\.(?!/?$)', '^\\./?$'],
  ['^.+\\.s?css$'],
]

/** app — composition root, внутренние импорты разрешены; остальные слои — только public API */
const fsdPublicApiPatterns = [
  {
    group: [
      '@/pages/*/**',
      '@/widgets/*/**',
      '@/features/*/**',
      '@/entities/*/**',
    ],
    message: 'Импортируйте слайсы только через public API: @/<layer>/<slice>',
  },
]

export default defineConfig([
  globalIgnores(['dist']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      js.configs.recommended,
      tseslint.configs.recommended,
      reactHooks.configs.flat.recommended,
      reactRefresh.configs.vite,
    ],
    plugins: {
      'simple-import-sort': simpleImportSort,
      boundaries,
    },
    settings: {
      'boundaries/include': ['src/**/*'],
      // Без резолвера TypeScript плагин не находит .ts-файлы и пути @/…, и правило слоёв не срабатывает
      'import/resolver': { typescript: { project: './tsconfig.app.json' } },
      'boundaries/dependency-nodes': ['import'],
      'boundaries/elements': [
        { type: 'shared', pattern: 'src/shared' },
        {
          type: 'entities',
          pattern: 'src/entities/*',
          capture: ['entity'],
        },
        {
          type: 'features',
          pattern: 'src/features/*',
          capture: ['feature'],
        },
        { type: 'widgets', pattern: 'src/widgets' },
        {
          type: 'pages',
          pattern: 'src/pages/*',
          capture: ['page'],
        },
        { type: 'app', pattern: 'src/app' },
      ],
    },
    rules: {
      'simple-import-sort/imports': ['error', { groups: importSortGroups }],
      'simple-import-sort/exports': 'error',
      'no-restricted-imports': ['error', { patterns: fsdPublicApiPatterns }],
      'boundaries/dependencies': [
        'error',
        {
          default: 'disallow',
          policies: [
            {
              from: { element: { type: 'shared' } },
              allow: [{ to: { element: { type: 'shared' } } }],
            },
            {
              from: {
                element: {
                  type: 'entities',
                  captured: { entity: '{{ from.element.captured.entity }}' },
                },
              },
              allow: [
                { to: { element: { type: 'shared' } } },
                {
                  to: {
                    element: {
                      type: 'entities',
                      captured: {
                        entity: '{{ from.element.captured.entity }}',
                      },
                    },
                  },
                },
              ],
            },
            {
              from: {
                element: {
                  type: 'features',
                  captured: { feature: '{{ from.element.captured.feature }}' },
                },
              },
              allow: [
                { to: { element: { type: 'entities' } } },
                { to: { element: { type: 'shared' } } },
                {
                  to: {
                    element: {
                      type: 'features',
                      captured: {
                        feature: '{{ from.element.captured.feature }}',
                      },
                    },
                  },
                },
              ],
            },
            {
              from: { element: { type: 'widgets' } },
              allow: [
                { to: { element: { type: 'features' } } },
                { to: { element: { type: 'entities' } } },
                { to: { element: { type: 'shared' } } },
                { to: { element: { type: 'widgets' } } },
              ],
            },
            {
              from: {
                element: {
                  type: 'pages',
                  captured: { page: '{{ from.element.captured.page }}' },
                },
              },
              allow: [
                { to: { element: { type: 'widgets' } } },
                { to: { element: { type: 'features' } } },
                { to: { element: { type: 'entities' } } },
                { to: { element: { type: 'shared' } } },
                {
                  to: {
                    element: {
                      type: 'pages',
                      captured: { page: '{{ from.element.captured.page }}' },
                    },
                  },
                },
              ],
            },
            {
              from: { element: { type: 'app' } },
              allow: [
                { to: { element: { type: 'pages' } } },
                { to: { element: { type: 'widgets' } } },
                { to: { element: { type: 'features' } } },
                { to: { element: { type: 'entities' } } },
                { to: { element: { type: 'shared' } } },
                { to: { element: { type: 'app' } } },
              ],
            },
          ],
        },
      ],
      '@typescript-eslint/no-unused-vars': [
        'error',
        {
          argsIgnorePattern: '^_',
          varsIgnorePattern: '^_',
          caughtErrorsIgnorePattern: '^_',
          destructuredArrayIgnorePattern: '^_',
        },
      ],
    },
    languageOptions: {
      globals: globals.browser,
    },
  },
  eslintConfigPrettier,
])
