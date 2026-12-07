import vueI18n from '@intlify/eslint-plugin-vue-i18n'
import skipFormatting from '@vue/eslint-config-prettier/skip-formatting'
import { defineConfigWithVueTs, vueTsConfigs } from '@vue/eslint-config-typescript'
import pluginVue from 'eslint-plugin-vue'
import vueA11y from 'eslint-plugin-vuejs-accessibility'

export default defineConfigWithVueTs(
  { ignores: ['dist/**', 'coverage/**', 'src/api/schema.d.ts'] },

  pluginVue.configs['flat/recommended'],
  vueTsConfigs.recommendedTypeChecked,

  // WCAG 2.1 AA (CLAUDE.md): labels, keyboard access, alt text.
  ...vueA11y.configs['flat/recommended'],

  // No user-facing string literals in components (CLAUDE.md): everything goes through vue-i18n.
  ...vueI18n.configs.recommended,
  {
    settings: {
      'vue-i18n': { localeDir: './src/locales/*.json', messageSyntaxVersion: '^11.0.0' },
    },
    rules: {
      '@intlify/vue-i18n/no-raw-text': ['error', { ignorePattern: '^[-–—·|/:()\\s]+$' }],
      '@intlify/vue-i18n/no-missing-keys': 'error',
      '@intlify/vue-i18n/no-unused-keys': ['error', { extensions: ['.ts', '.vue'] }],
      '@intlify/vue-i18n/no-v-html': 'error',
    },
  },

  {
    rules: {
      // `any` only with a comment explaining why (CLAUDE.md).
      '@typescript-eslint/no-explicit-any': 'error',
      'vue/block-lang': ['error', { script: { lang: 'ts' } }],
      'vue/component-api-style': ['error', ['script-setup']],
    },
  },

  // The i18n plugin also lints the locale JSON files; type-aware TypeScript rules don't apply to JSON.
  ...vueTsConfigs.disableTypeChecked.map((config) => ({ ...config, files: ['**/*.json'] })),

  skipFormatting,
)
