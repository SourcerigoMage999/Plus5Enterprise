import { createHash } from 'node:crypto'
import { copyFile, mkdir, readFile, writeFile } from 'node:fs/promises'
import { fileURLToPath, pathToFileURL } from 'node:url'

const required = ['PLUS5_REVIEW_PLAYWRIGHT', 'PLUS5_REVIEW_PASSWORD', 'PLUS5_HISTORY_CANONICAL_GROUP', 'PLUS5_HISTORY_CANONICAL_INDIVIDUAL']
if (required.some(key => !process.env[key])) throw new Error(`Provide ${required.join(', ')}.`)
const imported = await import(pathToFileURL(process.env.PLUS5_REVIEW_PLAYWRIGHT).href)
const { chromium } = imported.default ?? imported
const browser = await chromium.launch({ channel: 'msedge', headless: true })
const origin = process.env.PLUS5_REVIEW_APP_ORIGIN ?? 'http://127.0.0.1:5176'
const output = fileURLToPath(new URL('../../../docs/visual-acceptance/phase-11.2', import.meta.url))
const evidence = { phase: '11.2', realLogin: true, realApi: true, realSql: true,
  apiInterception: false, domMutation: false, businessWrites: 0, errors: [], screens: [], canonical: {} }
const cases = [
  { size: 'desktop', width: 1536, height: 1024, mode: 'group', email: 'povijest.grupa@plus5.local',
    canonical: process.env.PLUS5_HISTORY_CANONICAL_GROUP, hash: '9a7eb50d7cd75b4195f18a6bedbbf3b2d16114f8b326ad5e44a70c9a80903a37' },
  { size: 'mobile', width: 390, height: 844, mode: 'individual', email: 'povijest.individualno@plus5.local',
    canonical: process.env.PLUS5_HISTORY_CANONICAL_INDIVIDUAL, hash: '7709a9a63eb1ca1fda1e66213ad15aea91bd919b2e83e4ff087d82684b9b8c04' },
]

try {
  await mkdir(output, { recursive: true })
  for (const { size, width, height, mode, email, canonical, hash } of cases) {
    const reference = `${output}/canonical-${mode}.png`
    await copyFile(canonical, reference)
    evidence.canonical[mode] = createHash('sha256').update(await readFile(reference)).digest('hex')
    if (evidence.canonical[mode] !== hash) throw new Error(`Unexpected ${mode} canonical PNG.`)
    const context = await browser.newContext({ viewport: { width, height }, locale: 'hr-HR', deviceScaleFactor: 1 })
    const page = await context.newPage()
    page.setDefaultTimeout(20_000)
    await page.goto(`${origin}/auth/login`)
    await page.getByLabel('E-mail', { exact: true }).fill(email)
    await page.getByLabel('Lozinka', { exact: true }).fill(process.env.PLUS5_REVIEW_PASSWORD)
    await page.getByRole('button', { name: 'Prijavi se', exact: true }).click()
    await page.waitForURL(`${origin}/`)
    page.on('pageerror', error => evidence.errors.push(`${size}: ${error.message}`))
    page.on('console', message => { if (message.type() === 'error') evidence.errors.push(`${size}: ${message.text()}`) })
    await page.goto(`${origin}/history`)
    const detailResponse = predicate => page.waitForResponse(response => {
      const url = new URL(response.url())
      return response.request().method() === 'GET'
        && /^\/api\/v1\/lesson-sessions\/[^/]+\/history$/.test(url.pathname) && predicate(url)
    })
    const [response] = await Promise.all([detailResponse(() => true),
      page.getByRole('link', { name: 'Otvori detalj sata' }).click()])
    if (!response.ok()) throw new Error(`${mode} history detail HTTP ${response.status()}`)
    const payload = await response.json()
    if (payload.summary.isGroup !== (mode === 'group')) throw new Error(`Wrong history fixture for ${mode}.`)
    await page.getByRole('heading', { name: 'Planirano i izvedeno' }).waitFor()
    if (mode === 'individual') await page.getByRole('heading', { name: 'Audit poništavanja' }).waitFor()
    await page.evaluate(() => document.fonts.ready)
    const dimensions = await page.evaluate(() => {
      const profile = document.querySelector('.shell-global-actions')?.getBoundingClientRect()
      const actions = document.querySelector('.history-detail .history-actions')?.getBoundingClientRect()
      return { viewportWidth: innerWidth, viewportHeight: innerHeight, clientWidth: document.documentElement.clientWidth,
        scrollWidth: document.documentElement.scrollWidth, captureScrollY: scrollY, profilePresent: Boolean(profile),
        actionsProfileOverlap: Boolean(profile && actions && profile.left < actions.right && profile.right > actions.left
          && profile.top < actions.bottom && profile.bottom > actions.top) }
    })
    if (!dimensions.profilePresent || dimensions.scrollWidth > dimensions.clientWidth || dimensions.actionsProfileOverlap)
      throw new Error(`${size} layout failed: ${JSON.stringify(dimensions)}`)
    await page.screenshot({ path: `${output}/lesson-detail-${size}-${width}x${height}.png`, animations: 'disabled' })

    if (mode === 'group') {
      const [activity] = await Promise.all([detailResponse(url => url.searchParams.has('activityId')),
        page.locator('.history-detail-timeline li').filter({ hasText: 'Odgođena provjera' }).getByRole('button', { name: 'Povijest aktivnosti' }).click()])
      if (!activity.ok()) throw new Error(`Historical activity HTTP ${activity.status()}`)
      await page.getByRole('heading', { name: 'Stvarno korišteni materijali' }).waitFor()
      evidence.activityHistoryNavigation = true
    } else {
      const [lineage] = await Promise.all([detailResponse(url => url.searchParams.has('evidenceAttemptId')),
        page.getByRole('button', { name: 'Povijest Evidencea', exact: true }).click()])
      if (!lineage.ok()) throw new Error(`Historical Evidence HTTP ${lineage.status()}`)
      await page.getByRole('heading', { name: 'Povijest Evidencea', exact: true }).waitFor()
      evidence.evidenceNavigation = true
    }
    evidence.screens.push({ size, mode, ...dimensions, status: response.status(), lessonStatus: payload.summary.sessionStatus })
    await context.close()
  }
  await writeFile(`${output}/measurements.json`, `${JSON.stringify(evidence, null, 2)}\n`)
  if (evidence.errors.length) throw new Error(JSON.stringify(evidence))
  console.log(JSON.stringify(evidence))
} finally {
  await browser.close()
}
