import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { flushPromises, mount } from '@vue/test-utils'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'

import { i18n } from '@/i18n'
import SignInPage from '@/pages/SignInPage.vue'

const post = vi.fn()

vi.mock('@/api', () => ({
  api: { client: { POST: (...args: unknown[]) => post(...args), GET: vi.fn() } },
}))

function respond(status: number, body?: unknown, data?: unknown) {
  return Promise.resolve({ response: new Response(null, { status }), error: body, data })
}

/** The password step's answer: 200 with whether a second step is needed. */
const signedIn = () => respond(200, undefined, { twoFactorRequired: false })

async function mountPage(query: Record<string, string> = {}) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/sign-in', name: 'sign-in', component: SignInPage },
      { path: '/dashboard', name: 'dashboard', component: { template: '<p>dashboard</p>' } },
      { path: '/children/new', component: { template: '<p>add child</p>' } },
      { path: '/:rest(.*)*', component: { template: '<p>other</p>' } },
    ],
  })
  await router.push({ path: '/sign-in', query })
  const wrapper = mount(SignInPage, {
    global: { plugins: [i18n, router, [VueQueryPlugin, { queryClient: new QueryClient() }]] },
  })
  return { wrapper, router }
}

describe('Sign-in form', () => {
  beforeEach(() => post.mockReset())

  it('asks for an authenticator code when the account has two-factor, then signs in', async () => {
    post
      .mockReturnValueOnce(respond(200, undefined, { twoFactorRequired: true }))
      .mockReturnValueOnce(respond(204))
    const { wrapper, router } = await mountPage()

    await wrapper.get('#email').setValue('admin@example.com')
    await wrapper.get('#password').setValue('correct horse battery')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    expect(router.currentRoute.value.name).toBe('sign-in')
    await wrapper.get('#code').setValue('123 456')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    expect(post).toHaveBeenLastCalledWith('/api/v1/auth/sign-in/two-factor', {
      body: { code: '123 456', recoveryCode: null, rememberMe: false },
    })
    expect(router.currentRoute.value.fullPath).toBe('/dashboard')
  })

  it('can switch to a recovery code', async () => {
    post
      .mockReturnValueOnce(respond(200, undefined, { twoFactorRequired: true }))
      .mockReturnValueOnce(respond(204))
    const { wrapper } = await mountPage()
    await wrapper.get('#email').setValue('admin@example.com')
    await wrapper.get('#password').setValue('correct horse battery')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    await wrapper.get('form button[type="button"]').trigger('click')
    await wrapper.get('#recoveryCode').setValue('ABCDE-12345')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    expect(post).toHaveBeenLastCalledWith('/api/v1/auth/sign-in/two-factor', {
      body: { code: null, recoveryCode: 'ABCDE-12345', rememberMe: false },
    })
  })

  it('signs in with email and password, then goes where the user was heading', async () => {
    post.mockReturnValue(signedIn())
    const { wrapper, router } = await mountPage({ redirect: '/children/new' })

    await wrapper.get('#email').setValue('thandi@example.com')
    await wrapper.get('#password').setValue('correct horse battery')
    await wrapper.get('#remember').setValue(true)
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    expect(post).toHaveBeenCalledWith('/api/v1/auth/sign-in', {
      body: { email: 'thandi@example.com', password: 'correct horse battery', rememberMe: true },
    })
    expect(router.currentRoute.value.fullPath).toBe('/children/new')
  })

  it('ignores a redirect to another site', async () => {
    post.mockReturnValue(signedIn())
    const { wrapper, router } = await mountPage({ redirect: 'https://evil.example' })

    await wrapper.get('#email').setValue('a@example.com')
    await wrapper.get('#password').setValue('correct horse battery')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    expect(router.currentRoute.value.fullPath).toBe('/dashboard')
  })

  it('shows the translated error and stays on the page when the details are wrong', async () => {
    post.mockReturnValue(respond(401, { code: 'identity.invalid_credentials' }))
    const { wrapper, router } = await mountPage()

    await wrapper.get('#email').setValue('a@example.com')
    await wrapper.get('#password').setValue('wrong password here')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    expect(wrapper.get('[role="alert"]').text()).toContain('That email or password is wrong.')
    expect(router.currentRoute.value.name).toBe('sign-in')
  })

  it('offers to resend the confirmation email when the email is not confirmed', async () => {
    post
      .mockReturnValueOnce(respond(403, { code: 'identity.email_not_confirmed' }))
      .mockReturnValueOnce(respond(202))
    const { wrapper } = await mountPage()

    await wrapper.get('#email').setValue('new@example.com')
    await wrapper.get('#password').setValue('correct horse battery')
    await wrapper.get('form').trigger('submit')
    await flushPromises()
    await wrapper.get('[role="alert"] button').trigger('click')
    await flushPromises()

    expect(post).toHaveBeenLastCalledWith('/api/v1/auth/resend-confirmation', {
      body: { email: 'new@example.com' },
    })
    expect(wrapper.get('[role="status"]').text()).toContain('new confirmation email')
  })

  it('shows field errors next to their fields', async () => {
    post.mockReturnValue(
      respond(400, { code: 'validation.failed', errors: { email: ['identity.email_invalid'] } }),
    )
    const { wrapper } = await mountPage()

    await wrapper.get('#email').setValue('nope')
    await wrapper.get('#password').setValue('x')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    expect(wrapper.get('#email').attributes('aria-invalid')).toBe('true')
    expect(wrapper.get('#email').attributes('aria-describedby')).toBe('email-error')
    expect(wrapper.get('#email-error').text()).toContain('Enter a valid email address')
    expect(wrapper.find('[role="alert"]').exists()).toBe(false)
  })

  it('lets a child sign in with username and PIN on the second tab', async () => {
    post.mockReturnValue(respond(204))
    const { wrapper, router } = await mountPage()

    await wrapper.get('#signin-tab-child').trigger('click')
    expect(wrapper.get('#signin-tab-child').attributes('aria-selected')).toBe('true')
    await wrapper.get('#username').setValue('lerato')
    await wrapper.get('#pin').setValue('482915')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    expect(post).toHaveBeenCalledWith('/api/v1/auth/sign-in/child', {
      body: { username: 'lerato', pin: '482915' },
    })
    expect(router.currentRoute.value.fullPath).toBe('/dashboard')
  })

  it('moves between tabs with the arrow keys', async () => {
    const { wrapper } = await mountPage()

    await wrapper.get('#signin-tab-email').trigger('keydown', { key: 'ArrowRight' })

    expect(wrapper.get('#signin-tab-child').attributes('aria-selected')).toBe('true')
    expect(wrapper.get('#signin-tab-email').attributes('tabindex')).toBe('-1')
    expect(wrapper.find('#username').exists()).toBe(true)
  })
})
