/** What the course form edits; the slug is only sent when creating. */
export interface CourseFormValues {
  trackId: string
  level: string
  slug: string
  title: string
  summary: string
}

/**
 * A URL slug from a title, matching the server rule: lower-case letters, digits and single hyphens.
 * Accents are dropped ("Café" → "cafe"); anything else becomes a hyphen. Limited to 100 characters.
 */
export function slugify(title: string): string {
  return title
    .normalize('NFKD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .slice(0, 100)
    .replace(/-+$/g, '')
}
