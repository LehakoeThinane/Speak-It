<script setup lang="ts">
/**
 * The course builder for one version: modules (weeks) and their lesson items. Only a Draft can change; other
 * statuses are shown read-only. Every change sends the version's ETag (If-Match); if someone else saved first the
 * builder reloads and says so. Items can be dragged, and every drag has a button equivalent (move up / down), which
 * also carries an item across module boundaries, so nothing needs a pointer (WCAG 2.5.7).
 */
import { computed, reactive, ref } from 'vue'
import { useI18n } from 'vue-i18n'

import { api } from '@/api'
import {
  ITEM_TYPES,
  useCourse,
  useVersion,
  useVersionChange,
  type ChangeResult,
  type CourseModule,
  type CourseVersion,
  type ItemType,
  type LessonItem,
  type UpdateItemBody,
} from '@/api/catalogue'
import FormAlert from '@/components/FormAlert.vue'
import FormField from '@/components/FormField.vue'
import BaseBadge from '@/components/ui/BaseBadge.vue'
import BaseBreadcrumbs from '@/components/ui/BaseBreadcrumbs.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import BaseCard from '@/components/ui/BaseCard.vue'
import BaseDialog from '@/components/ui/BaseDialog.vue'
import BaseSelect from '@/components/ui/BaseSelect.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import ErrorState from '@/components/ui/ErrorState.vue'
import IconButton from '@/components/ui/IconButton.vue'
import SkeletonBlock from '@/components/ui/SkeletonBlock.vue'
import { useToast } from '@/composables/useToast'

import ItemEditor from './ItemEditor.vue'
import { itemStep, moveTo, shift } from './order'
import VersionStatusBadge from './VersionStatusBadge.vue'

const props = defineProps<{ versionId: string }>()

const { t } = useI18n()
const toast = useToast()
const query = useVersion(() => props.versionId)
const change = useVersionChange()
const version = computed(() => query.data.value)
const course = useCourse(() => version.value?.courseId ?? '')
const editable = computed(() => version.value?.status === 'Draft')
const busy = ref(false)

const problems = computed(() => version.value?.problems ?? {})
const problemCount = computed(() => Object.values(problems.value).reduce((n, codes) => n + codes.length, 0))
const problemText = (code: string) => t(`errors.${code}`, t('errors.generic'))
const id = () => props.versionId

/** Runs a change and reports the outcome; the version cache is updated by `changeVersion`. */
async function run(call: Parameters<typeof change>[1], success?: string): Promise<ChangeResult> {
  const current = version.value as CourseVersion
  busy.value = true
  const result = await change(current, call)
  busy.value = false
  if (result.ok) {
    if (success) toast.show(success)
  } else if (result.problem.code === 'catalogue.version_changed') {
    toast.show(t('errors.catalogue.version_changed'), 'info')
  }
  return result
}

function failMessage(result: ChangeResult): string | null {
  return result.ok ? null : problemText(result.problem.code)
}

// ---- Modules ----------------------------------------------------------------------------------------------------

const newModule = reactive<{ title: string; week: string | number }>({ title: '', week: '' })
const newModuleError = ref<string | null>(null)

async function addModule(): Promise<void> {
  const week = Number.parseInt(String(newModule.week), 10)
  const result = await run(
    (headers) =>
      api.client.POST('/api/v1/catalogue/versions/{versionId}/modules', {
        params: { path: { versionId: id() } },
        body: { title: newModule.title.trim(), week: Number.isNaN(week) ? nextWeek.value : week },
        headers,
      }),
    t('pages.admin.builder.moduleAdded'),
  )
  newModuleError.value = failMessage(result)
  if (result.ok) {
    newModule.title = ''
    newModule.week = ''
  }
}

const nextWeek = computed(() => {
  const weeks = (version.value?.modules ?? []).map((m) => Number(m.week))
  return weeks.length ? Math.max(...weeks) + 1 : 1
})

const moduleDialog = reactive<{
  open: boolean
  moduleId: string
  title: string
  week: string | number
  error: string
}>({
  open: false,
  moduleId: '',
  title: '',
  week: '',
  error: '',
})

function editModule(module: CourseModule): void {
  Object.assign(moduleDialog, {
    open: true,
    moduleId: module.id,
    title: module.title,
    week: String(module.week),
    error: '',
  })
}

async function saveModule(): Promise<void> {
  const result = await run(
    (headers) =>
      api.client.PUT('/api/v1/catalogue/versions/{versionId}/modules/{moduleId}', {
        params: { path: { versionId: id(), moduleId: moduleDialog.moduleId } },
        body: { title: moduleDialog.title.trim(), week: Number.parseInt(String(moduleDialog.week), 10) || 1 },
        headers,
      }),
    t('pages.admin.builder.saved'),
  )
  moduleDialog.error = failMessage(result) ?? ''
  if (result.ok) moduleDialog.open = false
}

async function moveModule(index: number, direction: -1 | 1): Promise<void> {
  const ids = (version.value?.modules ?? []).map((m) => m.id)
  await run((headers) =>
    api.client.PUT('/api/v1/catalogue/versions/{versionId}/modules/order', {
      params: { path: { versionId: id() } },
      body: { ids: shift(ids, index, direction) },
      headers,
    }),
  )
}

// ---- Removing (modules and items share one confirm dialog) ---------------------------------------------------------

const confirm = reactive<{ open: boolean; kind: 'module' | 'item'; targetId: string; name: string }>({
  open: false,
  kind: 'module',
  targetId: '',
  name: '',
})

function askRemove(kind: 'module' | 'item', targetId: string, name: string): void {
  Object.assign(confirm, { open: true, kind, targetId, name })
}

async function remove(): Promise<void> {
  const { kind, targetId } = confirm
  const result = await run(
    (headers) =>
      kind === 'module'
        ? api.client.DELETE('/api/v1/catalogue/versions/{versionId}/modules/{moduleId}', {
            params: { path: { versionId: id(), moduleId: targetId } },
            headers,
          })
        : api.client.DELETE('/api/v1/catalogue/versions/{versionId}/items/{itemId}', {
            params: { path: { versionId: id(), itemId: targetId } },
            headers,
          }),
    t('pages.admin.builder.removed'),
  )
  if (!result.ok && result.problem.code !== 'catalogue.version_changed') {
    toast.show(problemText(result.problem.code), 'error')
  }
  confirm.open = false
}

// ---- Items ------------------------------------------------------------------------------------------------------

const newItemType = reactive<Record<string, ItemType>>({})
const typeOptions = computed(() =>
  ITEM_TYPES.map((type) => ({ value: type, label: t(`pages.admin.itemTypes.${type}`) })),
)

const editor = reactive<{ open: boolean; moduleId: string; type: string; item?: LessonItem; key: number }>({
  open: false,
  moduleId: '',
  type: 'Video',
  key: 0,
})

function openNewItem(module: CourseModule): void {
  Object.assign(editor, {
    open: true,
    moduleId: module.id,
    type: newItemType[module.id] ?? 'Video',
    item: undefined,
  })
  editor.key++
}

function openItem(module: CourseModule, item: LessonItem): void {
  Object.assign(editor, { open: true, moduleId: module.id, type: item.type, item })
  editor.key++
}

function saveItem(body: UpdateItemBody): Promise<ChangeResult> {
  const item = editor.item
  return run(
    (headers) =>
      item
        ? api.client.PUT('/api/v1/catalogue/versions/{versionId}/items/{itemId}', {
            params: { path: { versionId: id(), itemId: item.id } },
            body,
            headers,
          })
        : api.client.POST('/api/v1/catalogue/versions/{versionId}/modules/{moduleId}/items', {
            params: { path: { versionId: id(), moduleId: editor.moduleId } },
            body: { ...body, type: editor.type },
            headers,
          }),
    item ? t('pages.admin.builder.saved') : t('pages.admin.builder.itemAdded'),
  )
}

function reorderItems(module: CourseModule, ids: string[]): Promise<ChangeResult> {
  return run((headers) =>
    api.client.PUT('/api/v1/catalogue/versions/{versionId}/modules/{moduleId}/items/order', {
      params: { path: { versionId: id(), moduleId: module.id } },
      body: { ids },
      headers,
    }),
  )
}

function moveItem(itemId: string, toModuleId: string, index: number): Promise<ChangeResult> {
  return run((headers) =>
    api.client.POST('/api/v1/catalogue/versions/{versionId}/items/{itemId}/move', {
      params: { path: { versionId: id(), itemId } },
      body: { toModuleId, index },
      headers,
    }),
  )
}

async function stepItem(moduleIndex: number, itemIndex: number, direction: -1 | 1): Promise<void> {
  const modules = version.value?.modules ?? []
  const module = modules[moduleIndex]
  const item = module?.items[itemIndex]
  if (!module || !item) return
  const step = itemStep(
    modules.map((m) => m.items.length),
    { moduleIndex, itemIndex },
    direction,
  )
  if (step.kind === 'reorder') {
    await reorderItems(
      module,
      step.order.map((i) => module.items[i]!.id),
    )
  } else if (step.kind === 'move') {
    await moveItem(item.id, modules[step.toModuleIndex]!.id, step.index)
  }
}

const canStep = (moduleIndex: number, itemIndex: number, direction: -1 | 1) =>
  itemStep(
    (version.value?.modules ?? []).map((m) => m.items.length),
    { moduleIndex, itemIndex },
    direction,
  ).kind !== 'none'

// ---- Drag and drop (pointer shortcut for the buttons above) -------------------------------------------------------

const dragging = ref<{ moduleIndex: number; itemIndex: number } | null>(null)

function onDragStart(event: DragEvent, moduleIndex: number, itemIndex: number): void {
  dragging.value = { moduleIndex, itemIndex }
  event.dataTransfer?.setData('text/plain', String(itemIndex))
  if (event.dataTransfer) event.dataTransfer.effectAllowed = 'move'
}

/** Drops before the item at `itemIndex` (or at the end of the module when `itemIndex` is its length). */
async function onDrop(moduleIndex: number, itemIndex: number): Promise<void> {
  const from = dragging.value
  dragging.value = null
  const modules = version.value?.modules ?? []
  const target = modules[moduleIndex]
  if (!from || !target) return
  const source = modules[from.moduleIndex]!
  const item = source.items[from.itemIndex]!

  if (from.moduleIndex === moduleIndex) {
    const to = itemIndex > from.itemIndex ? itemIndex - 1 : itemIndex
    if (to === from.itemIndex) return
    await reorderItems(
      target,
      moveTo(
        target.items.map((i) => i.id),
        from.itemIndex,
        to,
      ),
    )
  } else {
    await moveItem(item.id, target.id, itemIndex)
  }
}

const statusTone = (item: LessonItem) => ((problems.value[item.id]?.length ?? 0) > 0 ? 'warm' : 'success')
</script>

<template>
  <div class="flex flex-col gap-6">
    <BaseBreadcrumbs
      :items="[
        { label: t('pages.admin.courses.title'), to: { name: 'admin-courses' } },
        {
          label: course.data.value?.title ?? t('common.loading'),
          to: version ? { name: 'admin-course', params: { courseId: version.courseId } } : undefined,
        },
        { label: version ? t('pages.admin.versionNumber', { number: version.number }) : t('common.loading') },
      ]"
    />

    <ErrorState v-if="query.isError.value" @retry="query.refetch()" />
    <SkeletonBlock v-else-if="!version" class="h-96" />

    <template v-else>
      <header class="flex flex-wrap items-center gap-3">
        <h1 class="text-2xl font-semibold text-text">
          {{
            t('pages.admin.builder.heading', {
              title: course.data.value?.title ?? '',
              number: version.number,
            })
          }}
        </h1>
        <VersionStatusBadge :status="version.status" />
      </header>

      <FormAlert v-if="!editable" tone="info">{{ t('pages.admin.builder.readOnly') }}</FormAlert>

      <BaseCard v-if="editable" :aria-busy="busy">
        <h2 class="mb-2 text-lg font-semibold">{{ t('pages.admin.builder.checklist') }}</h2>
        <p v-if="problemCount === 0" class="text-success">{{ t('pages.admin.builder.ready') }}</p>
        <template v-else>
          <p class="mb-2 text-muted">{{ t('pages.admin.builder.problemCount', { count: problemCount }) }}</p>
          <ul v-if="problems.version" class="list-disc ps-5">
            <li v-for="code in problems.version" :key="code">{{ problemText(code) }}</li>
          </ul>
        </template>
      </BaseCard>

      <EmptyState
        v-if="version.modules.length === 0"
        :title="t('pages.admin.builder.emptyTitle')"
        :body="t('pages.admin.builder.emptyBody')"
      />

      <ol class="flex flex-col gap-4">
        <li v-for="(module, moduleIndex) in version.modules" :key="module.id">
          <BaseCard>
            <section :aria-labelledby="`module-${module.id}`" class="flex flex-col gap-3">
              <div class="flex flex-wrap items-center gap-2">
                <h2 :id="`module-${module.id}`" class="me-auto text-lg font-semibold">
                  {{ t('pages.admin.builder.moduleHeading', { week: module.week, title: module.title }) }}
                </h2>
                <template v-if="editable">
                  <IconButton
                    :label="t('pages.admin.builder.moduleUp', { title: module.title })"
                    :disabled="busy || moduleIndex === 0"
                    @click="moveModule(moduleIndex, -1)"
                  >
                    <svg viewBox="0 0 20 20" fill="currentColor" class="size-5" aria-hidden="true">
                      <path d="M10 4l-6 6h4v6h4v-6h4z" />
                    </svg>
                  </IconButton>
                  <IconButton
                    :label="t('pages.admin.builder.moduleDown', { title: module.title })"
                    :disabled="busy || moduleIndex === version.modules.length - 1"
                    @click="moveModule(moduleIndex, 1)"
                  >
                    <svg viewBox="0 0 20 20" fill="currentColor" class="size-5" aria-hidden="true">
                      <path d="M10 16l6-6h-4V4H8v6H4z" />
                    </svg>
                  </IconButton>
                  <BaseButton variant="secondary" @click="editModule(module)">
                    {{ t('pages.admin.builder.editModule') }}
                  </BaseButton>
                  <BaseButton variant="ghost" @click="askRemove('module', module.id, module.title)">
                    {{ t('pages.admin.builder.remove') }}
                  </BaseButton>
                </template>
              </div>

              <p v-for="code in problems[module.id] ?? []" :key="code" class="text-sm text-warm">
                {{ problemText(code) }}
              </p>

              <ol
                class="flex flex-col gap-2"
                :aria-label="t('pages.admin.builder.itemsOf', { title: module.title })"
              >
                <!-- Dragging is a pointer shortcut; the move up / down buttons in each row do the same by keyboard. -->
                <!-- eslint-disable-next-line vuejs-accessibility/no-static-element-interactions -->
                <li
                  v-for="(item, itemIndex) in module.items"
                  :key="item.id"
                  :draggable="editable && !busy"
                  :class="[
                    'flex flex-wrap items-center gap-2 rounded border border-border bg-surface p-2',
                    dragging?.moduleIndex === moduleIndex && dragging?.itemIndex === itemIndex
                      ? 'opacity-50'
                      : '',
                  ]"
                  @dragstart="onDragStart($event, moduleIndex, itemIndex)"
                  @dragend="dragging = null"
                  @dragover.prevent
                  @drop.prevent="onDrop(moduleIndex, itemIndex)"
                >
                  <svg
                    v-if="editable"
                    viewBox="0 0 20 20"
                    fill="currentColor"
                    class="size-5 cursor-grab text-muted"
                    aria-hidden="true"
                  >
                    <circle cx="7" cy="5" r="1.5" />
                    <circle cx="13" cy="5" r="1.5" />
                    <circle cx="7" cy="10" r="1.5" />
                    <circle cx="13" cy="10" r="1.5" />
                    <circle cx="7" cy="15" r="1.5" />
                    <circle cx="13" cy="15" r="1.5" />
                  </svg>
                  <BaseBadge tone="neutral">{{ t(`pages.admin.itemTypes.${item.type}`) }}</BaseBadge>
                  <span class="me-auto flex flex-col">
                    <span class="font-medium">{{ item.title }}</span>
                    <span class="text-sm text-muted">
                      {{ t('pages.admin.builder.minutes', { count: Number(item.estimatedMinutes) }) }}
                      <template v-if="item.isFreePreview">
                        · {{ t('pages.admin.builder.freePreview') }}</template
                      >
                      <template v-if="item.isGraded"> · {{ t('pages.admin.builder.graded') }}</template>
                    </span>
                    <span v-for="code in problems[item.id] ?? []" :key="code" class="text-sm text-warm">
                      {{ problemText(code) }}
                    </span>
                  </span>
                  <BaseBadge v-if="editable" :tone="statusTone(item)">
                    {{
                      statusTone(item) === 'success'
                        ? t('pages.admin.builder.itemOk')
                        : t('pages.admin.builder.itemNeedsWork')
                    }}
                  </BaseBadge>
                  <template v-if="editable">
                    <IconButton
                      :label="t('pages.admin.builder.itemUp', { title: item.title })"
                      :disabled="busy || !canStep(moduleIndex, itemIndex, -1)"
                      @click="stepItem(moduleIndex, itemIndex, -1)"
                    >
                      <svg viewBox="0 0 20 20" fill="currentColor" class="size-5" aria-hidden="true">
                        <path d="M10 4l-6 6h4v6h4v-6h4z" />
                      </svg>
                    </IconButton>
                    <IconButton
                      :label="t('pages.admin.builder.itemDown', { title: item.title })"
                      :disabled="busy || !canStep(moduleIndex, itemIndex, 1)"
                      @click="stepItem(moduleIndex, itemIndex, 1)"
                    >
                      <svg viewBox="0 0 20 20" fill="currentColor" class="size-5" aria-hidden="true">
                        <path d="M10 16l6-6h-4V4H8v6H4z" />
                      </svg>
                    </IconButton>
                  </template>
                  <BaseButton variant="secondary" @click="openItem(module, item)">
                    {{ editable ? t('pages.admin.builder.edit') : t('pages.admin.builder.view') }}
                  </BaseButton>
                  <BaseButton v-if="editable" variant="ghost" @click="askRemove('item', item.id, item.title)">
                    {{ t('pages.admin.builder.remove') }}
                  </BaseButton>
                </li>
                <!-- Drop zone at the end of the module, so items can be dragged into empty modules too. -->
                <!-- eslint-disable-next-line vuejs-accessibility/no-static-element-interactions -->
                <li
                  v-if="editable && dragging"
                  class="rounded border-2 border-dashed border-border p-3 text-center text-sm text-muted"
                  @dragover.prevent
                  @drop.prevent="onDrop(moduleIndex, module.items.length)"
                >
                  {{ t('pages.admin.builder.dropHere') }}
                </li>
              </ol>

              <div v-if="editable" class="flex flex-wrap items-end gap-2">
                <div class="min-w-48">
                  <BaseSelect
                    :id="`new-item-type-${module.id}`"
                    :model-value="newItemType[module.id] ?? 'Video'"
                    :label="t('pages.admin.builder.newItemType')"
                    :options="typeOptions"
                    @update:model-value="newItemType[module.id] = $event as ItemType"
                  />
                </div>
                <BaseButton variant="secondary" @click="openNewItem(module)">
                  {{ t('pages.admin.builder.addItem') }}
                </BaseButton>
              </div>
            </section>
          </BaseCard>
        </li>
      </ol>

      <BaseCard v-if="editable">
        <form class="flex flex-col gap-3" novalidate @submit.prevent="addModule">
          <h2 class="text-lg font-semibold">{{ t('pages.admin.builder.addModule') }}</h2>
          <FormAlert v-if="newModuleError">{{ newModuleError }}</FormAlert>
          <div class="grid gap-3 sm:grid-cols-[1fr_8rem]">
            <FormField
              id="new-module-title"
              v-model="newModule.title"
              :label="t('pages.admin.builder.moduleTitle')"
              :maxlength="200"
              required
            />
            <FormField
              id="new-module-week"
              v-model="newModule.week"
              type="number"
              inputmode="numeric"
              :min="1"
              :max="104"
              :label="t('pages.admin.builder.week')"
              :hint="t('pages.admin.builder.weekHint', { week: nextWeek })"
            />
          </div>
          <div>
            <BaseButton type="submit" :loading="busy" :disabled="!newModule.title.trim()">
              {{ t('pages.admin.builder.addModule') }}
            </BaseButton>
          </div>
        </form>
      </BaseCard>
    </template>

    <BaseDialog
      v-model:open="editor.open"
      variant="drawer"
      :title="editor.item ? editor.item.title : t('pages.admin.builder.addItem')"
    >
      <ItemEditor
        v-if="editor.open"
        :key="editor.key"
        :type="editor.type"
        :item="editor.item"
        :disabled="!editable"
        :save="saveItem"
        @saved="editor.open = false"
      />
    </BaseDialog>

    <BaseDialog v-model:open="moduleDialog.open" :title="t('pages.admin.builder.editModule')">
      <form id="module-form" class="flex flex-col gap-3" novalidate @submit.prevent="saveModule">
        <FormAlert v-if="moduleDialog.error">{{ moduleDialog.error }}</FormAlert>
        <FormField
          id="module-title"
          v-model="moduleDialog.title"
          :label="t('pages.admin.builder.moduleTitle')"
          :maxlength="200"
          required
        />
        <FormField
          id="module-week"
          v-model="moduleDialog.week"
          type="number"
          inputmode="numeric"
          :min="1"
          :max="104"
          :label="t('pages.admin.builder.week')"
          required
        />
      </form>
      <template #footer>
        <BaseButton variant="secondary" @click="moduleDialog.open = false">{{
          t('common.cancel')
        }}</BaseButton>
        <BaseButton type="submit" form="module-form" :loading="busy">{{
          t('pages.admin.builder.saveModule')
        }}</BaseButton>
      </template>
    </BaseDialog>

    <BaseDialog v-model:open="confirm.open" :title="t('pages.admin.builder.confirmTitle')">
      <p>
        {{
          confirm.kind === 'module'
            ? t('pages.admin.builder.confirmModule', { title: confirm.name })
            : t('pages.admin.builder.confirmItem', { title: confirm.name })
        }}
      </p>
      <template #footer>
        <BaseButton variant="secondary" @click="confirm.open = false">{{ t('common.cancel') }}</BaseButton>
        <BaseButton variant="danger" :loading="busy" @click="remove">{{
          t('pages.admin.builder.remove')
        }}</BaseButton>
      </template>
    </BaseDialog>
  </div>
</template>
