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
  // Dates are shown in the user's own time zone (stored as UTC on the server).
  datetimeFormats: {
    en: {
      short: { year: 'numeric', month: 'short', day: 'numeric' },
      long: { year: 'numeric', month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit' },
    },
  },
})
