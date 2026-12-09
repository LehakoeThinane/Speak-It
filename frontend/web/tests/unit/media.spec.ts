import { describe, expect, it, vi } from 'vitest'

import { CHUNK_SIZE, isProcessing, uploadHeaders, type UploadTicket } from '@/api/media'

const get = vi.hoisted(() => vi.fn())
vi.mock('@/api', () => ({ api: { client: { GET: get } } }))

function ticket(endpoint: string): UploadTicket {
  return {
    endpoint,
    headers: { AuthorizationSignature: 'sig', AuthorizationExpire: '123' },
    metadata: { videoId: 'v1' },
    expiresAt: '2026-12-09T12:00:00Z',
    providerVideoId: 'p1',
  }
}

describe('upload headers', () => {
  it('adds the antiforgery token for the local host on our own origin', async () => {
    get.mockResolvedValue({ data: { headerName: 'X-XSRF-TOKEN', token: 'tok' } })

    const headers = await uploadHeaders(ticket('/api/v1/media/local-uploads'), 'http://localhost:8080')

    expect(headers).toEqual({
      AuthorizationSignature: 'sig',
      AuthorizationExpire: '123',
      'X-XSRF-TOKEN': 'tok',
    })
  })

  it('never sends the antiforgery token to another origin', async () => {
    get.mockClear()

    const headers = await uploadHeaders(
      ticket('https://video.bunnycdn.com/tusupload'),
      'http://localhost:8080',
    )

    expect(headers).toEqual({ AuthorizationSignature: 'sig', AuthorizationExpire: '123' })
    expect(get).not.toHaveBeenCalled()
  })
})

describe('video status', () => {
  it('keeps polling only while the host is still working', () => {
    expect(isProcessing('Uploading')).toBe(true)
    expect(isProcessing('Encoding')).toBe(true)
    expect(isProcessing('Ready')).toBe(false)
    expect(isProcessing('Failed')).toBe(false)
    expect(isProcessing(undefined)).toBe(false)
  })

  it("uploads in chunks under Bunny's 30 MB limit", () => {
    expect(CHUNK_SIZE).toBeLessThan(30 * 1024 * 1024)
  })
})
