/** Shared look of text-like controls (input, select, textarea): 44 px tall, token colours, error border. */
export function controlClass(invalid: boolean): string[] {
  return [
    'min-h-11 w-full rounded-lg border bg-surface px-3 py-2 text-base text-text',
    'transition-[border-color,box-shadow] duration-150 ease-out placeholder:text-muted',
    // A soft glow joins the focus outline so the active field is easy to find.
    'focus-visible:border-primary focus-visible:shadow-glow-primary',
    'disabled:cursor-not-allowed disabled:bg-surface-muted disabled:text-muted',
    invalid ? 'border-danger border-2' : 'border-border hover:border-muted',
  ]
}

/** Ids for a field's hint and error, joined for aria-describedby (undefined when there are none). */
export function describedBy(id: string, hasHint: boolean, hasErrors: boolean): string | undefined {
  return [hasHint ? `${id}-hint` : '', hasErrors ? `${id}-error` : ''].filter(Boolean).join(' ') || undefined
}
