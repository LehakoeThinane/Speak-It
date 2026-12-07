import { createI18n } from 'vue-i18n'

import en from './locales/en.json'

export type MessageSchema = typeof en

/**
 * All user-facing text lives in src/locales (CLAUDE.md). English only in v1; more languages are added as new JSON
 * files. Messages are precompiled at build time (see vite.config.ts), so no runtime compiler is shipped.
 */
export const i18n = createI18n<[MessageSchema], 'en'>({
  legacy: false,
  locale: 'en',
  fallbackLocale: 'en',
  messages: { en },
})
