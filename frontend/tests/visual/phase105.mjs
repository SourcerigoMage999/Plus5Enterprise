import { createHash } from 'node:crypto'
import { copyFile, mkdir, readFile, writeFile } from 'node:fs/promises'
import { fileURLToPath, pathToFileURL } from 'node:url'

const required = ['PLUS5_REVIEW_PLAYWRIGHT', 'PLUS5_REVIEW_EMAIL', 'PLUS5_REVIEW_PASSWORD',
  'PLUS5_REVIEW_LESSON_SESSION_ID', 'PLUS5_CLOSURE_CANONICAL']
if (required.some(key => !process.env[key])) throw new Error(`Provide ${required.join(', ')}.`)

const imported = await import(pathToFileURL(process.env.PLUS5_REVIEW_PLAYWRIGHT).href)
const { chromium } = imported.default ?? imported
const origin = process.env.PLUS5_REVIEW_APP_ORIGIN ?? 'http://127.0.0.1:5175'
const route = `/board/sessions/${process.env.PLUS5_REVIEW_LESSON_SESSION_ID}`
const output = fileURLToPath(new URL('../../../docs/visual-acceptance/phase-10.5', import.meta.url))
const evidence = { phase: '10.5', realLogin: true, realApi: true, realSql: true,
  apiInterception: false, domMutation: false, errors: [], screens: [] }
const browser = await chromium.launch({ channel: 'msedge', headless: true })

try {
  await mkdir(output, { recursive: true })
  await copyFile(process.env.PLUS5_CLOSURE_CANONICAL, `${output}/canonical.png`)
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
    await page.goto(`${origin}${route}`)
    const awaitResponse = (suffix, method) => page.waitForResponse(response => response.request().method() === method
      && new URL(response.url()).pathname.endsWith(suffix))
    const read = awaitResponse('/closure-preview', 'GET')
    await page.getByRole('link', { name: 'Završi sat', exact: true }).click()
    const preview = await read
    if (!preview.ok()) throw new Error(`Closure API returned ${preview.status()}.`)
    await page.getByRole('heading', { name: 'Sažetak izvedbe sata' }).waitFor()
    if (await page.getByLabel('Uključi u Evidence').isChecked()) throw new Error('Evidence must start unchecked.')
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
    if (size === 'mobile') await page.getByRole('heading', { name: 'Evidence za završetak' }).scrollIntoViewIfNeeded()
    const captureScrollY = await page.evaluate(() => scrollY)
    await page.screenshot({ path: `${output}/lesson-closure-${size}-${width}x${height}.png`, animations: 'disabled' })

    if (size === 'mobile') {
      await page.getByLabel('Status cilja').selectOption('PartiallyAchieved')
      await page.getByLabel('Bilješke za sat').fill('Ponoviti uvod na idućem satu.')
      await page.getByLabel('Uključi u Evidence').check()
      const exclude = page.getByLabel(/Potvrđujem izostavljanje/)
      if (await exclude.isVisible()) await exclude.check()
      await page.getByLabel(/Potvrđujem pregled aktivnosti/).check()
      const complete = awaitResponse('/complete', 'POST')
      await page.getByRole('button', { name: 'Spremi i završi' }).click()
      const completed = await complete
      if (!completed.ok()) throw new Error(`Completion returned ${completed.status()}.`)
      await page.getByRole('heading', { name: 'Završen sat' }).waitFor()
      await page.getByLabel('Razlog poništavanja').fill('Provjera auditiranog poništavanja testnog sata.')
      await page.getByLabel('Potvrđujem poništavanje sata.').check()
      await page.getByLabel('Potvrđujem invalidaciju Evidencea ovog sata.').check()
      const voidWrite = awaitResponse('/void', 'POST')
      await page.getByRole('button', { name: 'Poništi sat' }).click()
      const voided = await voidWrite
      if (!voided.ok()) throw new Error(`Void returned ${voided.status()}.`)
      await page.getByRole('heading', { name: 'Poništen sat' }).waitFor()
      evidence.completedStatus = completed.status()
      evidence.voidedStatus = voided.status()
    }

    evidence.screens.push({ size, ...dimensions, captureScrollY, previewStatus: preview.status() })
    await context.close()
  }
  await writeFile(`${output}/measurements.json`, `${JSON.stringify(evidence, null, 2)}\n`)
  if (evidence.errors.length) throw new Error(JSON.stringify(evidence))
  console.log(JSON.stringify(evidence))
} finally {
  await browser.close()
}
