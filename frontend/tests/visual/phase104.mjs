import { createHash } from 'node:crypto'
import { copyFile, mkdir, readFile, writeFile } from 'node:fs/promises'
import { fileURLToPath, pathToFileURL } from 'node:url'

const required = ['PLUS5_REVIEW_PLAYWRIGHT', 'PLUS5_REVIEW_EMAIL', 'PLUS5_REVIEW_PASSWORD',
  'PLUS5_REVIEW_LESSON_SESSION_ID', 'PLUS5_LIVE_SUMMARY_CANONICAL']
if (required.some(key => !process.env[key])) throw new Error(`Provide ${required.join(', ')}.`)

const imported = await import(pathToFileURL(process.env.PLUS5_REVIEW_PLAYWRIGHT).href)
const { chromium } = imported.default ?? imported
const origin = process.env.PLUS5_REVIEW_APP_ORIGIN ?? 'http://127.0.0.1:5175'
const route = `/board/sessions/${process.env.PLUS5_REVIEW_LESSON_SESSION_ID}`
const output = fileURLToPath(new URL('../../../docs/visual-acceptance/phase-10.4', import.meta.url))
const evidence = { phase: '10.4', realLogin: true, realApi: true, realSql: true,
  apiInterception: false, domMutation: false, browserBusinessWrites: 0, errors: [], screens: [] }
const browser = await chromium.launch({ channel: 'msedge', headless: true })

try {
  await mkdir(output, { recursive: true })
  await copyFile(process.env.PLUS5_LIVE_SUMMARY_CANONICAL, `${output}/canonical.png`)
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
        && ['POST', 'PUT', 'PATCH', 'DELETE'].includes(request.method())) evidence.browserBusinessWrites++
    })
    await page.goto(`${origin}${route}`)
    const readSummary = () => page.waitForResponse(response => response.request().method() === 'GET'
      && new URL(response.url()).pathname.endsWith('/live-summary'))
    const read = readSummary()
    await page.getByRole('link', { name: 'Sažetak sata', exact: true }).click()
    const response = await read
    if (!response.ok()) throw new Error(`Live Summary API returned HTTP ${response.status()}.`)
    const summary = await response.json()
    if (summary.progress.planned.partial !== 1 || summary.coverage.participantsWithoutSubmissionCount !== 1
      || summary.accuracy.status !== 'HiddenPendingFeedback') throw new Error('Expected the committed mixed-feedback fixture.')
    await page.getByRole('heading', { name: 'Planirano i izvedeno' }).waitFor()
    const results = page.getByRole('region', { name: 'Rezultati dosadašnjeg rada' })
    await results.getByText('Povratna informacija čeka objavu').first().waitFor()
    await page.evaluate(() => document.fonts.ready)
    const dimensions = await page.evaluate(() => {
      const profile = document.querySelector('.app-shell-global-profile')?.getBoundingClientRect()
      const actions = document.querySelector('.live-summary-actions')?.getBoundingClientRect()
      return { viewportWidth: innerWidth, viewportHeight: innerHeight,
        clientWidth: document.documentElement.clientWidth, scrollWidth: document.documentElement.scrollWidth,
        actionsProfileOverlap: Boolean(profile && actions && profile.left < actions.right
          && profile.right > actions.left && profile.top < actions.bottom && profile.bottom > actions.top) }
    })
    if (dimensions.scrollWidth > dimensions.clientWidth || dimensions.actionsProfileOverlap)
      throw new Error(`${size} layout check failed: ${JSON.stringify(dimensions)}`)
    if (size === 'mobile') await results.getByRole('heading', { level: 2 }).scrollIntoViewIfNeeded()
    const captureScrollY = await page.evaluate(() => scrollY)
    await page.screenshot({ path: `${output}/live-summary-${size}-${width}x${height}.png`, animations: 'disabled' })

    if (size === 'desktop') {
      const detailRead = readSummary()
      await page.getByRole('button', { name: 'Povijest aktivnosti Odgođena provjera' }).click()
      const detail = await detailRead
      if (!detail.ok()) throw new Error(`Material history received HTTP ${detail.status()}.`)
      const materials = (await detail.json()).history.materialUsages.items
      if (materials.length !== 3 || materials[0].materialVersionId !== materials[2].materialVersionId)
        throw new Error('Expected three distinct committed material usage segments.')
      await page.getByRole('heading', { name: 'Stvarno korišteni materijali' }).waitFor()
      evidence.materialHistoryVerified = true
    }

    await page.getByRole('link', { name: 'Natrag na Ploču' }).click()
    await page.waitForURL(url => url.pathname === route)
    await page.getByRole('heading', { name: 'Ploča učitelja' }).waitFor()
    evidence.screens.push({ size, ...dimensions, captureScrollY, summaryStatus: response.status(), returnedToBoard: true })
    await context.close()
  }
  await writeFile(`${output}/measurements.json`, `${JSON.stringify(evidence, null, 2)}\n`)
  if (evidence.errors.length || evidence.browserBusinessWrites) throw new Error(JSON.stringify(evidence))
  console.log(JSON.stringify(evidence))
} finally {
  await browser.close()
}
