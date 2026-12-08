import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'

import { describe, expect, it } from 'vitest'

// Vitest runs from the project root (frontend/web).
const css = readFileSync(resolve(process.cwd(), 'src/design/tokens.css'), 'utf8')

/* Reads the --es-* variables of one theme block straight from tokens.css, so the test can't drift from it. */

function theme(selector: ':root' | '.dark'): Record<string, string> {
  const start = css.indexOf(`${selector} {`)
  const block = css.slice(start, css.indexOf('}', start))
  return Object.fromEntries(
    [...block.matchAll(/--es-([\w-]+):\s*(#[0-9a-f]{6})/gi)].map((m) => [m[1]!, m[2]!]),
  )
}

function luminance(hex: string): number {
  const [r, g, b] = [1, 3, 5].map((i) => {
    const c = parseInt(hex.slice(i, i + 2), 16) / 255
    return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4
  })
  return 0.2126 * r! + 0.7152 * g! + 0.0722 * b!
}

function contrast(a: string, b: string): number {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x)
  return (hi! + 0.05) / (lo! + 0.05)
}

// [foreground, background, minimum ratio]: 4.5 for text (WCAG 1.4.3), 3 for borders/fills (1.4.11).
const pairs: [string, string, number][] = [
  ['text', 'bg', 4.5],
  ['text', 'surface', 4.5],
  ['text', 'surface-muted', 4.5],
  ['muted', 'bg', 4.5],
  ['muted', 'surface', 4.5],
  ['muted', 'surface-muted', 4.5],
  ['on-primary', 'primary', 4.5],
  ['on-primary', 'primary-hover', 4.5],
  ['on-accent', 'accent', 4.5],
  ['on-accent', 'accent-hover', 4.5],
  ['on-header', 'header', 4.5],
  ['primary', 'surface', 4.5],
  ['primary', 'bg', 4.5],
  ['primary', 'surface-muted', 4.5],
  ['accent', 'surface', 4.5],
  ['warm', 'surface', 4.5],
  ['success', 'surface', 4.5],
  ['danger', 'surface', 4.5],
  ['danger', 'bg', 4.5],
  ['info', 'surface', 4.5],
  ['focus', 'bg', 3],
  ['focus', 'surface', 3],
]

describe.each([':root', '.dark'] as const)('tokens contrast (%s)', (selector) => {
  const t = theme(selector)
  const light = theme(':root')
  const value = (name: string): string => t[name] ?? light[name]!

  it.each(pairs)('%s on %s ≥ %d:1', (fg, bg, min) => {
    expect(contrast(value(fg), value(bg))).toBeGreaterThanOrEqual(min)
  })
})
