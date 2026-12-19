import { createHash } from 'node:crypto'
import { copyFile, mkdir, readFile, writeFile } from 'node:fs/promises'
import { fileURLToPath, pathToFileURL } from 'node:url'

const required = ['PLUS5_REVIEW_PLAYWRIGHT', 'PLUS5_REVIEW_EMAIL', 'PLUS5_REVIEW_PASSWORD', 'PLUS5_HISTORY_CANONICAL']
if (required.some(key => !process.env[key])) throw new Error(`Provide ${required.join(', ')}.`)
const imported = await import(pathToFileURL(process.env.PLUS5_REVIEW_PLAYWRIGHT).href)
const { chromium } = imported.default ?? imported
const browser = await chromium.launch({ channel: 'msedge', headless: true })
const origin = process.env.PLUS5_REVIEW_APP_ORIGIN ?? 'http://127.0.0.1:5176'
const output = fileURLToPath(new URL('../../../docs/visual-acceptance/phase-11.1', import.meta.url))
const evidence = { phase: '11.1', realLogin: true, realApi: true, realSql: true,
  apiInterception: false, domMutation: false, businessWrites: 0, errors: [], screens: [] }

try {
  await mkdir(output, { recursive: true })
  await copyFile(process.env.PLUS5_HISTORY_CANONICAL, `${output}/canonical.png`)
  evidence.canonicalSha256 = createHash('sha256').update(await readFile(`${output}/canonical.png`)).digest('hex')
  if (evidence.canonicalSha256 !== '245c3a37907d7774ba1fca0f0fd3155b68a1b304963d81b4909e0384149ecb88')
    throw new Error('Unexpected canonical PNG.')

  for (const [size, width, height] of [['desktop', 1536, 1024], ['mobile', 390, 844]]) {
    const context = await browser.newContext({ viewport: { width, height }, locale: 'hr-HR',
      timezoneId: 'America/Los_Angeles', deviceScaleFactor: 1 })
    const page = await context.newPage()
    page.setDefaultTimeout(20_000)
    await page.goto(`${origin}/auth/login`)
    await page.getByLabel('E-mail', { exact: true }).fill(process.env.PLUS5_REVIEW_EMAIL)
    await page.getByLabel('Lozinka', { exact: true }).fill(process.env.PLUS5_REVIEW_PASSWORD)
    await page.getByRole('button', { name: 'Prijavi se', exact: true }).click()
    await page.waitForURL(`${origin}/`)
    page.on('pageerror', error => evidence.errors.push(`${size}: ${error.message}`))
    page.on('console', message => { if (message.type() === 'error') evidence.errors.push(`${size}: ${message.text()}`) })
    await page.goto(`${origin}/board`)
    const responsePromise = page.waitForResponse(response => response.request().method() === 'GET'
      && new URL(response.url()).pathname === '/api/v1/lesson-sessions/history')
    await page.getByRole('link', { name: 'Povijest sati', exact: true }).click()
    const response = await responsePromise
    if (!response.ok()) throw new Error(`History API returned ${response.status()}.`)
    const payload = await response.json()
    const allRows = page.getByRole('link', { name: 'Otvori zapis sata' })
    if (!payload.items.some(row => row.status === 'Completed') || !payload.items.some(row => row.status === 'Voided'))
      throw new Error('History fixture requires completed and voided rows.')
    await allRows.first().waitFor()
    await page.evaluate(() => document.fonts.ready)
    const dimensions = await page.evaluate(() => {
      const profile = document.querySelector('.shell-global-actions')?.getBoundingClientRect()
      const actions = Array.from(document.querySelectorAll('.history-actions, .history-prepare'), node => node.getBoundingClientRect())
      return { viewportWidth: innerWidth, viewportHeight: innerHeight, clientWidth: document.documentElement.clientWidth,
        scrollWidth: document.documentElement.scrollWidth, captureScrollY: scrollY,
        profilePresent: Boolean(profile),
        actionsProfileOverlap: Boolean(profile && actions.some(action => profile.left < action.right
          && profile.right > action.left && profile.top < action.bottom && profile.bottom > action.top)) }
    })
    if (!dimensions.profilePresent || dimensions.scrollWidth > dimensions.clientWidth || dimensions.actionsProfileOverlap)
      throw new Error(`${size} layout failed: ${JSON.stringify(dimensions)}`)
    await page.screenshot({ path: `${output}/lesson-history-${size}-${width}x${height}.png`, animations: 'disabled' })

    if (size === 'desktop') {
      await allRows.first().click()
      await page.getByRole('heading', { name: 'Zapis završetka sata' }).waitFor()
      await page.getByRole('link', { name: 'Povijest sati', exact: true }).click()
      await allRows.first().waitFor()
      evidence.existingClosureRecordNavigation = true
    }
    evidence.screens.push({ size, ...dimensions, status: response.status(), renderedRows: payload.items.length })
    await context.close()
  }
  await writeFile(`${output}/measurements.json`, `${JSON.stringify(evidence, null, 2)}\n`)
  if (evidence.errors.length) throw new Error(JSON.stringify(evidence))
  console.log(JSON.stringify(evidence))
} finally {
  await browser.close()
}
