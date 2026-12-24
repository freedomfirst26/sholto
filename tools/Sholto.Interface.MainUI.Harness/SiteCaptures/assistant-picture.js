// Makes the README's picture of an assistant at work, pictures/own-ai.webp: the website's demo (site/index.html, #ai) as
// reduced motion shows it, with all three requests answered beside the real app.
// Run from the repo root after capture.sh:  node tools/Sholto.Interface.MainUI.Harness/SiteCaptures/assistant-picture.js
// Needs Playwright's Chromium and ffmpeg; the page loads its fonts from Google Fonts.
const { chromium } = require('playwright');
const { execFileSync } = require('child_process');
const fs = require('fs'), os = require('os'), path = require('path');
(async () => {
  const root = path.join(__dirname, '../../..'), dir = fs.mkdtempSync(path.join(os.tmpdir(), 'own-ai-')), png = path.join(dir, 'own-ai.png');
  const b = await chromium.launch();
  const p = await b.newPage({ viewport: { width: 1200, height: 900 }, deviceScaleFactor: 1.5, reducedMotion: 'reduce' });
  await p.goto('file://' + path.join(root, 'site/index.html'));
  await p.evaluate(() => document.fonts.ready);
  await p.addStyleTag({ content: '.bar{display:none}' });   // the sticky top bar would cover part of it
  const demo = p.locator('#ai .duo.live');
  await demo.scrollIntoViewIfNeeded();
  await p.waitForTimeout(1000);
  await demo.screenshot({ path: png });
  await b.close();
  execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-i', png, '-c:v', 'libwebp', '-quality', '82', path.join(root, 'pictures/own-ai.webp')]);
  fs.unlinkSync(png); fs.rmdirSync(dir);
})();
