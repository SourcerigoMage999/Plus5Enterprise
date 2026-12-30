import { createHash } from 'node:crypto'
import { copyFile, mkdir, readFile, writeFile } from 'node:fs/promises'
import { fileURLToPath, pathToFileURL } from 'node:url'

const required = ['PLUS5_REVIEW_PLAYWRIGHT', 'PLUS5_REVIEW_EMAIL', 'PLUS5_REVIEW_PASSWORD', 'PLUS5_HOMEWORK_CANONICAL']
if (required.some(key => !process.env[key])) throw new Error(`Provide ${required.join(', ')}.`)
const imported = await import(pathToFileURL(process.env.PLUS5_REVIEW_PLAYWRIGHT).href)
const { chromium } = imported.default ?? imported
const browser = await chromium.launch({ channel: 'msedge', headless: true })
const origin = process.env.PLUS5_REVIEW_APP_ORIGIN ?? 'http://127.0.0.1:5176'
const output = fileURLToPath(new URL('../../../docs/visual-acceptance/phase-12.2', import.meta.url))
const evidence = { phase: '12.2', realLogin: true, realApi: true, realSql: true,
  apiInterception: false, domMutation: false, businessWrites: 0, errors: [], screens: [] }

try {
  await mkdir(output, { recursive: true })
  await copyFile(process.env.PLUS5_HOMEWORK_CANONICAL, `${output}/canonical.png`)
  evidence.canonicalSha256 = createHash('sha256').update(await readFile(`${output}/canonical.png`)).digest('hex')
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
    await page.goto(`${origin}/homework`)
    await page.getByRole('link', {name: /Nova domaća zadaća/}).click()
    await page.getByText('Grupi ili dijelu grupe').click()
    await page.locator('.he-people button').first().click()
    for (const name of ['Ana Primjer', 'Filip Primjer'])
      await page.locator('.he-people button').filter({ hasText: new RegExp("^" + name + "$") }).click()
    const title = 'Reading · A day at school · ' + (size === 'desktop' ? 'A' : 'B')
    await page.getByLabel('Naziv domaće zadaće').fill(title)
    await page.getByLabel('Cilj (neobvezno)').fill('Razumijevanje kratkog teksta')
    await page.getByLabel('Upute za učenika').fill('Pročitaj priču i u bilježnicu napiši pet rečenica o školskom danu.')
    await page.getByLabel(/Rok predaje/).fill('2030-03-20T18:00')
    await page.locator('.he-heading').scrollIntoViewIfNeeded()
    await page.evaluate(() => document.fonts.ready)
    const dimensions = await page.evaluate(() => {
      const profile = document.querySelector('.shell-global-actions')?.getBoundingClientRect()
      const actions = Array.from(document.querySelectorAll('.he-actions'), node => node.getBoundingClientRect())
      return { viewportWidth: innerWidth, viewportHeight: innerHeight, clientWidth: document.documentElement.clientWidth,
        scrollWidth: document.documentElement.scrollWidth, captureScrollY: scrollY,
        profilePresent: Boolean(profile),
        actionsProfileOverlap: Boolean(profile && actions.some(action => profile.left < action.right
          && profile.right > action.left && profile.top < action.bottom && profile.bottom > action.top)) }
    })
    if (!dimensions.profilePresent || dimensions.scrollWidth > dimensions.clientWidth || dimensions.actionsProfileOverlap)
      throw new Error(`${size} layout failed: ${JSON.stringify(dimensions)}`)
    await page.screenshot({ path: `${output}/homework-${size}-${width}x${height}.png`, animations: 'disabled' })

    const preview = page.waitForResponse(r => r.url().endsWith('/editor/preview'))
    await page.getByText('Pregledaj i dodijeli').click()
    const response = await preview
    if (!response.ok() || (await response.json()).students.length !== 2) throw Error('Preview ' + response.status())
    const commit = page.waitForResponse(r => r.url().endsWith('/editor/commands'))
    await page.getByText('Potvrdi dodjelu').click()
    const receipt = await commit
    if (!receipt.ok()) throw Error('Activation ' + receipt.status())
    evidence.businessWrites++
    await page.waitForURL(origin + '/homework')
    await page.getByText(title, { exact: true }).first().waitFor()
    evidence.screens.push({ size, ...dimensions, preview: response.status(), activation: receipt.status(), overview: true })
    await context.close()
  }
  await writeFile(`${output}/measurements.json`, `${JSON.stringify(evidence, null, 2)}\n`)
  if (evidence.errors.length) throw new Error(JSON.stringify(evidence))
  console.log(JSON.stringify(evidence))
} finally {
  await browser.close()
}
