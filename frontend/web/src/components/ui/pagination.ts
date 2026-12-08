export type PageItem = number | 'gap'

/** Page numbers to show: always first, last, and one either side of the current page, with gaps between. */
export function pageItems(current: number, total: number): PageItem[] {
  if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1)
  const pages = new Set([1, total, current - 1, current, current + 1].filter((p) => p >= 1 && p <= total))
  const sorted = [...pages].sort((a, b) => a - b)
  const items: PageItem[] = []
  sorted.forEach((page, i) => {
    if (i > 0 && page - sorted[i - 1]! > 1) items.push('gap')
    items.push(page)
  })
  return items
}
