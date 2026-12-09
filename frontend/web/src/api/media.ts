import { useQuery } from '@tanstack/vue-query'
import { toValue, type MaybeRefOrGetter } from 'vue'
import * as tus from 'tus-js-client'

import { api } from '.'
import type { components } from './schema'

export type Video = components['schemas']['VideoDto']
export type UploadTicket = components['schemas']['VideoUploadTicket']
export type CreatedVideo = components['schemas']['CreateVideoResponse']

/** Bunny accepts TUS chunks only under 30 MB (and Cloudflare caps request bodies at 100 MB): 25 MB leaves room. */
export const CHUNK_SIZE = 25 * 1024 * 1024

export const mediaKeys = {
  video: (id: string) => ['media', 'video', id] as const,
}

/** True while the host is still receiving or encoding the file, so the status is worth polling. */
export const isProcessing = (status: string | undefined) => status === 'Uploading' || status === 'Encoding'

/** A video's record; polls every 2 seconds while it is uploading or encoding. */
export function useVideo(videoId: MaybeRefOrGetter<string | null | undefined>) {
  return useQuery({
    queryKey: () => mediaKeys.video(toValue(videoId) ?? ''),
    enabled: () => !!toValue(videoId),
    queryFn: async () => {
      const { data, response } = await api.client.GET('/api/v1/media/videos/{videoId}', {
        params: { path: { videoId: toValue(videoId)! } },
      })
      if (!data) throw new Error(`HTTP ${response.status}`)
      return data
    },
    refetchInterval: (query) => (isProcessing(query.state.data?.status) ? 2000 : false),
  })
}

/** Creates the video record and returns where to upload its file. */
export async function createVideo(title: string): Promise<CreatedVideo> {
  const { data, response } = await api.client.POST('/api/v1/media/videos', { body: { title } })
  if (!data) throw new Error(`HTTP ${response.status}`)
  return data
}

/**
 * The headers for the TUS requests. The ticket's own headers (Bunny's signature and expiry) always go. The local
 * fake host is part of our API, so its writes also need the antiforgery token; it is never sent to another origin.
 */
export async function uploadHeaders(
  ticket: UploadTicket,
  origin = globalThis.location?.origin ?? 'http://localhost',
): Promise<Record<string, string>> {
  const headers = { ...ticket.headers }
  if (new URL(ticket.endpoint, origin).origin === origin) {
    const { data } = await api.client.GET('/api/v1/antiforgery')
    if (data) headers[data.headerName] = data.token
  }
  return headers
}

export interface UploadCallbacks {
  onProgress: (sent: number, total: number) => void
  onSuccess: () => void
  onError: (error: Error) => void
}

/** Starts a resumable upload straight to the video host. Returns the upload so the caller can abort it. */
export async function startUpload(
  file: File,
  ticket: UploadTicket,
  callbacks: UploadCallbacks,
): Promise<tus.Upload> {
  const upload = new tus.Upload(file, {
    endpoint: ticket.endpoint,
    headers: await uploadHeaders(ticket),
    metadata: { ...ticket.metadata, filename: file.name, filetype: file.type },
    chunkSize: CHUNK_SIZE,
    retryDelays: [0, 3000, 10000, 30000],
    removeFingerprintOnSuccess: true,
    onProgress: callbacks.onProgress,
    onSuccess: callbacks.onSuccess,
    onError: callbacks.onError,
  })
  upload.start()
  return upload
}
