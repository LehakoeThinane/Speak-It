import { computed, ref, toValue, type MaybeRefOrGetter } from 'vue'

/**
 * Placeholder progress for the demo: which lessons a learner has marked done, kept in this browser only.
 * Stage 3 step 3 (the Learning module) replaces it with real, server-side progress; until then completing a lesson
 * does not unlock "after the previous item" lessons on the server.
 */
const STORAGE_KEY = 'es.demoProgress'

type Store = Record<string, string[]>

function read(): Store {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    const parsed: unknown = raw ? JSON.parse(raw) : {}
    return typeof parsed === 'object' && parsed !== null ? (parsed as Store) : {}
  } catch {
    return {}
  }
}

const store = ref<Store>(read())

function save(): void {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(store.value))
  } catch {
    // Storage full or blocked: progress just isn't remembered.
  }
}

export function useDemoProgress(enrolmentId: MaybeRefOrGetter<string>) {
  const done = computed(() => new Set(store.value[toValue(enrolmentId)] ?? []))

  function isDone(itemId: string): boolean {
    return done.value.has(itemId)
  }

  function markDone(itemId: string): void {
    const id = toValue(enrolmentId)
    if (isDone(itemId)) return
    store.value = { ...store.value, [id]: [...(store.value[id] ?? []), itemId] }
    save()
  }

  function count(itemIds: readonly string[]): number {
    return itemIds.filter((i) => done.value.has(i)).length
  }

  return { isDone, markDone, count }
}

/** How many lessons are marked done on an enrolment (reactive). Used for dashboard totals. */
export function demoDoneCount(enrolmentId: string): number {
  return store.value[enrolmentId]?.length ?? 0
}
