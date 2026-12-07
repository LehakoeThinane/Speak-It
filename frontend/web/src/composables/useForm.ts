import { ref } from 'vue'
import { useI18n } from 'vue-i18n'

import { readProblem, type Problem } from '@/api/problems'

interface ApiResult {
  response: Response
  error?: unknown
}

/**
 * Submit state for a form that calls the API: pending flag, the form-level error code, and field errors.
 * Field errors are only shown next to their field; codes without a field show at the top of the form.
 */
export function useForm() {
  const i18n = useI18n()
  const pending = ref(false)
  const problem = ref<Problem | null>(null)

  /** Runs the call. Returns true on success; on failure, keeps the problem for display. */
  async function run(call: () => Promise<ApiResult>): Promise<boolean> {
    pending.value = true
    problem.value = null
    try {
      const { response, error } = await call()
      if (response.ok) {
        return true
      }
      problem.value = readProblem(error, response)
      return false
    } catch {
      problem.value = { status: 0, code: 'network', fields: {} }
      return false
    } finally {
      pending.value = false
    }
  }

  /** Sets an error found in the browser (for example "passwords don't match"), using the same display. */
  function fail(code: string, field?: string): void {
    problem.value = { status: 0, code, fields: field ? { [field]: [code] } : {} }
  }

  function clear(): void {
    problem.value = null
  }

  /** Translated messages for one field. */
  function fieldErrors(field: string): string[] {
    return (problem.value?.fields[field] ?? []).map(message)
  }

  /** The form-level message, unless every error belongs to a field shown on the form. */
  function formError(): string | null {
    const p = problem.value
    if (!p) return null
    if (Object.keys(p.fields).length > 0 && p.code === 'validation.failed') return null
    return message(p.code)
  }

  function message(code: string): string {
    const key = `errors.${code}`
    return i18n.te(key) ? i18n.t(key) : i18n.t('errors.generic')
  }

  return { pending, problem, run, fail, clear, fieldErrors, formError }
}
