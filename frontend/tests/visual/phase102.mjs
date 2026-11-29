import { copyFile, mkdir, readFile, writeFile } from 'node:fs/promises'
import { createHash } from 'node:crypto'
import { fileURLToPath, pathToFileURL } from 'node:url'

const required = [
  'PLUS5_REVIEW_PLAYWRIGHT', 'PLUS5_REVIEW_EMAIL', 'PLUS5_REVIEW_PASSWORD',
  'PLUS5_REVIEW_LESSON_SESSION_ID', 'PLUS5_ACTIVITY_RUNTIME_CANONICAL',
]
if (required.some(key => !process.env[key])) throw new Error(`Provide ${required.join(', ')}.`)

const imported = await import(pathToFileURL(process.env.PLUS5_REVIEW_PLAYWRIGHT).href)
const { chromium } = imported.default ?? imported
const origin = process.env.PLUS5_REVIEW_APP_ORIGIN ?? 'http://127.0.0.1:5173'
const route = `/board/sessions/${process.env.PLUS5_REVIEW_LESSON_SESSION_ID}`
const output = fileURLToPath(new URL('../../../docs/visual-acceptance/phase-10.2', import.meta.url))
const evidence = { phase: '10.2', realApi: true, realSql: true, authBypass: false,
  apiInterception: false, domMutation: false, setupWrites: 0, captureWrites: 0, errors: [], screens: [] }
const browser = await chromium.launch({ channel: 'msedge', headless: true })

try {
  await mkdir(output, { recursive: true })
  await copyFile(process.env.PLUS5_ACTIVITY_RUNTIME_CANONICAL, `${output}/canonical.png`)
  evidence.canonicalSha256 = createHash('sha256').update(await readFile(`${output}/canonical.png`)).digest('hex')
  for (const [size, width, height] of [['desktop', 1536, 1024], ['mobile', 390, 844]]) {
    const context = await browser.newContext({ viewport: { width, height }, locale: 'hr-HR', deviceScaleFactor: 1 })
    const page = await context.newPage()
    page.setDefaultTimeout(15_000)
    await page.goto(`${origin}/auth/login`)
    await page.getByLabel('E-mail', { exact: true }).fill(process.env.PLUS5_REVIEW_EMAIL)
    await page.getByLabel('Lozinka', { exact: true }).fill(process.env.PLUS5_REVIEW_PASSWORD)
    await page.getByRole('button', { name: 'Prijavi se', exact: true }).click()
    await page.waitForURL(`${origin}/`)
    page.on('pageerror', error => evidence.errors.push(`${size}: ${error.message}`))
    page.on('console', item => {
      if (item.type() === 'error') evidence.errors.push(`${size}: ${item.text()}`)
    })
    let capturing = false
    page.on('request', request => {
      if (request.url().includes('/api/') && request.method() === 'POST') {
        if (capturing) evidence.captureWrites++
        else evidence.setupWrites++
      }
    })
    const sessionResponse = page.waitForResponse(response =>
      new URL(response.url()).pathname.endsWith(route.replace('/board/sessions/', '/lesson-sessions/'))
      && response.request().method() === 'GET')
    await page.goto(`${origin}${route}`)
    if (!(await sessionResponse).ok()) throw new Error('Lesson Session recovery did not return HTTP 200.')
    await page.getByRole('heading', { name: 'Ploča učitelja' }).waitFor()

    if (size === 'desktop' && await page.getByRole('button', { name: 'Pokreni aktivnost' }).isVisible()) {
      const response = page.waitForResponse(item => item.url().endsWith('/transition') && item.request().method() === 'POST')
      await page.getByRole('button', { name: 'Pokreni aktivnost' }).click()
      if (!(await response).ok()) throw new Error('The activity transition did not commit.')
    }
    await page.getByRole('button', { name: 'Pauziraj aktivnost' }).waitFor()
    capturing = true
    if (size === 'mobile') await page.getByRole('heading', { name: 'Povezani materijal' }).scrollIntoViewIfNeeded()
    await page.evaluate(() => document.fonts.ready)
    const dimensions = await page.evaluate(() => {
      const profile = document.querySelector('.app-shell-global-profile')?.getBoundingClientRect()
      const actions = document.querySelector('.teacher-board-actions')?.getBoundingClientRect()
      const overlap = Boolean(profile && actions && profile.left < actions.right
        && profile.right > actions.left && profile.top < actions.bottom && profile.bottom > actions.top)
      return { viewportWidth: innerWidth, viewportHeight: innerHeight,
        clientWidth: document.documentElement.clientWidth, scrollWidth: document.documentElement.scrollWidth,
        scrollY, actionsProfileOverlap: overlap }
    })
    if (dimensions.scrollWidth > dimensions.clientWidth || dimensions.actionsProfileOverlap)
      throw new Error(`${size} layout check failed: ${JSON.stringify(dimensions)}`)
    await page.screenshot({ path: `${output}/activity-runtime-${size}-${width}x${height}.png`, animations: 'disabled' })
    evidence.screens.push({ size, ...dimensions })
    await context.close()
  }
  if (evidence.errors.length || evidence.captureWrites) process.exitCode = 1
  await writeFile(`${output}/measurements.json`, `${JSON.stringify(evidence, null, 2)}\n`)
  console.log(JSON.stringify(evidence))
} finally {
  await browser.close()
}
