// Re-makes site/assets/social-card.jpg (the 1200x630 link-preview card) from card.html.
// Run from the repo root:  node tools/site-card/render.js
// Needs Playwright's Chromium and ffmpeg; card.html loads its fonts from Google Fonts.
const { chromium } = require('playwright');
const { execFileSync } = require('child_process');
const path = require('path');
(async () => {
  const dir = __dirname, png = path.join(dir, 'card.png');
  const b = await chromium.launch();
  const p = await b.newPage({ viewport: { width: 1200, height: 630 }, deviceScaleFactor: 1 });
  await p.goto('file://' + path.join(dir, 'card.html'));
  await p.evaluate(() => document.fonts.ready);
  await p.waitForTimeout(500);
  await p.screenshot({ path: png });
  await b.close();
  // q:v 7 keeps the card under site/check.py's 120 KB still budget.
  execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-i', png, '-q:v', '7',
    path.join(dir, '../../site/assets/social-card.jpg')]);
  require('fs').unlinkSync(png);
})();
