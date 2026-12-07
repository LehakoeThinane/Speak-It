import type { components } from './schema'

import { createApiClient } from './client'

export type MeResponse = components['schemas']['MeResponse']

/**
 * The app-wide API client. `onUnauthorized` is wired up in main.ts once the router exists.
 */
export const api = createApiClient({
  onUnauthorized: () => unauthorizedHandler(),
})

let unauthorizedHandler: () => void = () => undefined

export function setUnauthorizedHandler(handler: () => void): void {
  unauthorizedHandler = handler
}
