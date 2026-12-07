import { describe, expect, it } from 'vitest'

import { readProblem } from '@/api/problems'

const res = (status: number) => new Response(null, { status })

describe('readProblem', () => {
  it('reads the code and field errors from Problem Details', () => {
    const problem = readProblem(
      { code: 'validation.failed', errors: { email: ['identity.email_invalid'], pin: ['a', 42] } },
      res(400),
    )

    expect(problem).toEqual({
      status: 400,
      code: 'validation.failed',
      fields: { email: ['identity.email_invalid'], pin: ['a'] },
    })
  })

  it.each([
    [429, 'rate_limited'],
    [500, 'server.error'],
    [503, 'server.error'],
    [400, 'generic'],
  ])('falls back to a sensible code for HTTP %i without a body', (status, code) => {
    expect(readProblem(undefined, res(status)).code).toBe(code)
  })

  it('ignores a body that is not an object', () => {
    expect(readProblem('oops', res(400))).toEqual({ status: 400, code: 'generic', fields: {} })
  })
})
