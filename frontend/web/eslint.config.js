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
  {
    rules: {
      // Every label points at its control with for/id (wrapping alone is not required on top of that).
      'vuejs-accessibility/label-has-for': ['error', { required: { every: ['id'] } }],
    },
  },

  // No user-facing string literals in components (CLAUDE.md): everything goes through vue-i18n.
  ...vueI18n.configs.recommended,
  {
    settings: {
      'vue-i18n': { localeDir: './src/locales/*.json', messageSyntaxVersion: '^11.0.0' },
    },
    rules: {
      '@intlify/vue-i18n/no-raw-text': ['error', { ignorePattern: '^[-–—·|/:()\\s]+$' }],
      '@intlify/vue-i18n/no-missing-keys': 'error',
      // errors.* keys are looked up from API error codes (composables/useForm.ts); page titles from route meta;
      // admin labels from server enum values (version status, track code, item type, unlock kind).
      '@intlify/vue-i18n/no-unused-keys': [
        'error',
        {
          extensions: ['.ts', '.vue'],
          ignores: [
            '/^errors\\./',
            '/^pages\\..+\\.title$/',
            '/^pages\\.admin\\.(status|tracks|itemTypes|unlock|upload\\.status|review\\.done)\\./',
            '/^pages\\.lesson\\.lockReasons\\./',
            '/^preferences\\.themes\\./',
            '/^pages\\.dashboard\\.(greeting|start|tips)\\b/',
            '/^app\\.(home|courses|myLearning|adminCourses)$/',
          ],
        },
      ],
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
