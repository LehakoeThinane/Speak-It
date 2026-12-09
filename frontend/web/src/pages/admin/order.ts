/** Pure helpers for reordering in the course builder (unit tested). */

/** A copy of `ids` with the entry at `from` moved to `to` (both clamped to the list). */
export function moveTo<T>(ids: readonly T[], from: number, to: number): T[] {
  const copy = [...ids]
  if (from < 0 || from >= copy.length) return copy
  const [moved] = copy.splice(from, 1)
  copy.splice(Math.max(0, Math.min(to, copy.length)), 0, moved as T)
  return copy
}

/** A copy of `ids` with the entry at `index` moved one place (`-1` up, `+1` down); unchanged at the edges. */
export function shift<T>(ids: readonly T[], index: number, direction: -1 | 1): T[] {
  const target = index + direction
  return target < 0 || target >= ids.length ? [...ids] : moveTo(ids, index, target)
}

export interface ItemPlace {
  moduleIndex: number
  itemIndex: number
}

export type ItemStep =
  | { kind: 'reorder'; order: number[] }
  | { kind: 'move'; toModuleIndex: number; index: number }
  | { kind: 'none' }

/**
 * Where "move up / move down" takes an item. Inside its module it swaps with its neighbour; at the top of a
 * module "up" moves it to the end of the module before, and at the bottom "down" moves it to the start of the
 * module after. So keyboard users can reach every place that dragging can (WCAG 2.5.7).
 */
export function itemStep(itemCounts: readonly number[], place: ItemPlace, direction: -1 | 1): ItemStep {
  const count = itemCounts[place.moduleIndex] ?? 0
  const target = place.itemIndex + direction
  if (target >= 0 && target < count) {
    const order = shift(
      Array.from({ length: count }, (_, i) => i),
      place.itemIndex,
      direction,
    )
    return { kind: 'reorder', order }
  }

  const otherModule = place.moduleIndex + direction
  if (otherModule < 0 || otherModule >= itemCounts.length) return { kind: 'none' }
  return {
    kind: 'move',
    toModuleIndex: otherModule,
    index: direction === -1 ? (itemCounts[otherModule] ?? 0) : 0,
  }
}
