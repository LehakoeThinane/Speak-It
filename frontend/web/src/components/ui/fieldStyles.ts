/** Shared look of text-like controls (input, select, textarea): 44 px tall, token colours, error border. */
export function controlClass(invalid: boolean): string[] {
  return [
    'min-h-11 w-full rounded-md border bg-surface px-3 py-2 text-base text-text',
    'transition-colors duration-150 ease-out placeholder:text-muted',
    'disabled:cursor-not-allowed disabled:bg-surface-muted disabled:text-muted',
    invalid ? 'border-danger border-2' : 'border-border hover:border-muted',
  ]
}

/** Ids for a field's hint and error, joined for aria-describedby (undefined when there are none). */
export function describedBy(id: string, hasHint: boolean, hasErrors: boolean): string | undefined {
  return [hasHint ? `${id}-hint` : '', hasErrors ? `${id}-error` : ''].filter(Boolean).join(' ') || undefined
}
