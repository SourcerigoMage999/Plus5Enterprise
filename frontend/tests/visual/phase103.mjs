import { createHash } from 'node:crypto'
import { copyFile, mkdir, readFile, writeFile } from 'node:fs/promises'
import { fileURLToPath, pathToFileURL } from 'node:url'

const required = ['PLUS5_REVIEW_PLAYWRIGHT', 'PLUS5_REVIEW_EMAIL', 'PLUS5_REVIEW_PASSWORD',
  'PLUS5_REVIEW_LESSON_SESSION_ID', 'PLUS5_DIAGNOSTIC_CANONICAL']
if (required.some(key => !process.env[key])) throw new Error(`Provide ${required.join(', ')}.`)

const imported = await import(pathToFileURL(process.env.PLUS5_REVIEW_PLAYWRIGHT).href)
const { chromium } = imported.default ?? imported
const origin = process.env.PLUS5_REVIEW_APP_ORIGIN ?? 'http://127.0.0.1:5174'
const route = `/board/sessions/${process.env.PLUS5_REVIEW_LESSON_SESSION_ID}`
const output = fileURLToPath(new URL('../../../docs/visual-acceptance/phase-10.3', import.meta.url))
const evidence = { phase: '10.3', realLogin: true, realApi: true, realSql: true,
  apiInterception: false, domMutation: false, browserBusinessWrites: 0, errors: [], screens: [] }
const browser = await chromium.launch({ channel: 'msedge', headless: true })

try {
  await mkdir(output, { recursive: true })
  await copyFile(process.env.PLUS5_DIAGNOSTIC_CANONICAL, `${output}/canonical.png`)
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
    page.on('console', message => {
      if (message.type() === 'error') evidence.errors.push(`${size}: ${message.text()}`)
    })
    page.on('request', request => {
      if (new URL(request.url()).pathname.includes('/api/v1/lesson-sessions/')
        && ['POST', 'PUT', 'PATCH', 'DELETE'].includes(request.method()))
        evidence.browserBusinessWrites++
    })
    await page.goto(`${origin}${route}`)
    const read = page.waitForResponse(response => response.request().method() === 'GET'
      && new URL(response.url()).pathname.endsWith('/diagnostic'))
    await page.getByRole('region', { name: 'Pregled rada učenika' }).getByRole('link', { name: 'Lana Kovač' }).click()
    const response = await read
    if (!response.ok()) throw new Error(`Diagnostic API returned HTTP ${response.status()}.`)
    const { page: diagnostic } = await response.json()
    const activities = diagnostic.activities
    const corrected = activities.flatMap(activity => activity.segments).flatMap(segment => segment.tasks)
      .flatMap(task => task.attempts).find(attempt => attempt.corrections.length > 0)
    if (diagnostic.participantName !== 'Lana Kovač' || !corrected || corrected.original.isCorrect === corrected.effective.isCorrect)
      throw new Error('Expected a committed correction in the demo fixture.')
    await page.getByRole('heading', { name: 'Pregled rada pojedinog učenika' }).waitFor()
    await page.getByText('Odaberi odgovor.', { exact: true }).first().click()
    const history = page.getByRole('heading', { name: 'Povijest ispravaka' })
    await history.waitFor()
    await page.locator('.student-diagnostic-header').scrollIntoViewIfNeeded()
    await page.evaluate(() => document.fonts.ready)
    const dimensions = await page.evaluate(() => {
      const profile = document.querySelector('.app-shell-global-profile')?.getBoundingClientRect()
      const actions = document.querySelector('.student-diagnostic-actions')?.getBoundingClientRect()
      const overlap = Boolean(profile && actions && profile.left < actions.right
        && profile.right > actions.left && profile.top < actions.bottom && profile.bottom > actions.top)
      return { viewportWidth: innerWidth, viewportHeight: innerHeight,
        clientWidth: document.documentElement.clientWidth, scrollWidth: document.documentElement.scrollWidth,
        actionsProfileOverlap: overlap }
    })
    if (dimensions.scrollWidth > dimensions.clientWidth || dimensions.actionsProfileOverlap)
      throw new Error(`${size} layout check failed: ${JSON.stringify(dimensions)}`)
    if (size === 'mobile') await history.scrollIntoViewIfNeeded()
    const captureScrollY = await page.evaluate(() => scrollY)
    await page.screenshot({ path: `${output}/student-diagnostic-${size}-${width}x${height}.png`, animations: 'disabled' })
    await page.getByRole('link', { name: 'Natrag na Ploču' }).click()
    await page.waitForURL(url => url.pathname === route)
    await page.getByRole('heading', { name: 'Ploča učitelja' }).waitFor()
    evidence.screens.push({ size, ...dimensions, captureScrollY, diagnosticStatus: response.status(), correctionVisible: true, returnedToBoard: true })
    await context.close()
  }
  await writeFile(`${output}/measurements.json`, `${JSON.stringify(evidence, null, 2)}\n`)
  if (evidence.errors.length || evidence.browserBusinessWrites) throw new Error(JSON.stringify(evidence))
  console.log(JSON.stringify(evidence))
} finally {
  await browser.close()
}
