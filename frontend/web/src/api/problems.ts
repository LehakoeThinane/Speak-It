/** The parts of an RFC 9457 Problem Details response the UI uses. */
export interface Problem {
  status: number
  /** Stable code from the API, e.g. "identity.invalid_credentials". Translated under `errors.*`. */
  code: string
  /** Field name (camelCase) → error codes. */
  fields: Record<string, string[]>
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

/** Reads a failed response's body into a {@link Problem}; anything unexpected becomes a generic error. */
export function readProblem(error: unknown, response: Response): Problem {
  const body = isRecord(error) ? error : {}
  const code = typeof body.code === 'string' ? body.code : fallbackCode(response.status)

  const fields: Record<string, string[]> = {}
  if (isRecord(body.errors)) {
    for (const [field, codes] of Object.entries(body.errors)) {
      if (Array.isArray(codes)) {
        fields[field] = codes.filter((c): c is string => typeof c === 'string')
      }
    }
  }

  return { status: response.status, code, fields }
}

function fallbackCode(status: number): string {
  if (status === 429) return 'rate_limited'
  if (status >= 500) return 'server.error'
  return 'generic'
}
