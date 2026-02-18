const { chromium } = require('playwright');

(async () => {
  const browser = await chromium.launch({ headless: false });
  const page = await browser.newPage();

  console.log('=== TEST OVĚŘENÍ MOCK DAT NA STRÁNCE ===\n');
  await page.goto('http://localhost:5083');
  await page.waitForLoadState('networkidle');

  // 1. Ověř tržní režim
  console.log('=== 1. TRŽNÍ REŽIM ===');
  const regimeText = await page.locator('.regime-banner').first().textContent();
  console.log('Text banneru:', regimeText?.replace(/\s+/g, ' ').trim().substring(0, 150));

  const regimeType = regimeText?.includes('RISK-ON');
  console.log('✓ Obsahuje RISK-ON:', regimeType);

  const hasVIX = regimeText?.includes('VIX');
  const hasSPY = regimeText?.includes('SPY');
  const hasDXY = regimeText?.includes('DXY');
  console.log('✓ Obsahuje VIX:', hasVIX);
  console.log('✓ Obsahuje SPY:', hasSPY);
  console.log('✓ Obsahuje DXY:', hasDXY);

  // 2. Ověř alerty - podle MockAlertService
  console.log('\n=== 2. ALERTY ===');
  const alert1 = await page.locator('text=NFLX prosel Fallen Angel').isVisible().catch(() => false);
  const alert2 = await page.locator('text=CPI data').isVisible().catch(() => false);
  const alert3 = await page.locator('text=AAPL earnings').isVisible().catch(() => false);

  console.log('✓ Alert "NFLX prosel Fallen Angel" viditelný:', alert1);
  console.log('✓ Alert "CPI data" viditelný:', alert2);
  console.log('✓ Alert "AAPL earnings" viditelný:', alert3);

  // 3. Ověř signály - podle MockSignalService
  console.log('\n=== 3. SIGNÁLY ===');
  const signals = await page.locator('.signal-row').all();
  console.log('Celkový počet signálů:', signals.length);

  // První signál by měl být NVDA (nejvyšší confidence 78%)
  const signal1Ticker = await page.locator('.signal-row').first().locator('.signal-ticker-link').textContent();
  console.log('✓ První signál ticker:', signal1Ticker?.trim(), '(očekáván: NVDA)');

  const signal1Direction = await page.locator('.signal-row').first().locator('.badge.bg-success').textContent().catch(() => null);
  console.log('✓ První signál směr:', signal1Direction?.trim(), '(očekáván: LONG)');

  // Ověř že jsou všechny očekávané tickery
  const allTickersText = await page.locator('.signal-ticker-link').allTextContents();
  console.log('✓ Všechny tickery:', allTickersText.map(t => t.trim()));
  console.log('  Očekávány: NVDA, EUR/USD, GBP/USD, AAPL, XLE (seřazeno dle confidence)');

  const hasNVDA = allTickersText.some(t => t.trim() === 'NVDA');
  const hasEURUSD = allTickersText.some(t => t.includes('EUR/USD'));
  const hasGBPUSD = allTickersText.some(t => t.includes('GBP/USD'));
  const hasAAPL = allTickersText.some(t => t.trim() === 'AAPL');
  const hasXLE = allTickersText.some(t => t.trim() === 'XLE');

  console.log('  ✓ NVDA:', hasNVDA);
  console.log('  ✓ EUR/USD:', hasEURUSD);
  console.log('  ✓ GBP/USD:', hasGBPUSD);
  console.log('  ✓ AAPL:', hasAAPL);
  console.log('  ✓ XLE:', hasXLE);

  // 4. Ověř confidence progress bars
  console.log('\n=== 4. CONFIDENCE PROGRESS BARS ===');
  const confidenceBars = await page.locator('.confidence-bar .progress-bar').all();
  console.log('Počet confidence barů:', confidenceBars.length);

  for (let i = 0; i < Math.min(3, confidenceBars.length); i++) {
    const width = await confidenceBars[i].getAttribute('style');
    const colorClass = await confidenceBars[i].getAttribute('class');
    console.log(`  Bar ${i+1}: ${width} | ${colorClass}`);
  }

  // 5. Ověř sektory
  console.log('\n=== 5. SEKTORY ===');
  const sectorLinks = await page.locator('#sectors-card a.fw-semibold').all();
  const sectorTickers = [];
  for (const link of sectorLinks.slice(0, 5)) {
    const text = await link.textContent();
    sectorTickers.push(text?.trim());
  }
  console.log('✓ Prvních 5 sektorů:', sectorTickers);
  console.log('  Očekávány: XLK, XLC, XLF, XLV, XLI (nebo podobné dle mock dat)');

  // 6. Ověř ekonomické události
  console.log('\n=== 6. EKONOMICKÉ UDÁLOSTI ===');
  const eventRows = await page.locator('#events-card .d-flex.align-items-center.px-3.py-2').all();
  console.log('Počet událostí:', eventRows.length);

  const eventNames = [];
  for (const row of eventRows.slice(0, 5)) {
    const nameElement = await row.locator('.fw-semibold').first();
    const name = await nameElement.textContent();
    eventNames.push(name?.trim());
  }
  console.log('✓ Názvy událostí:', eventNames);

  // Ověř impact badges
  const highImpact = await page.locator('.ot-impact-high').count();
  const mediumImpact = await page.locator('.ot-impact-medium').count();
  const lowImpact = await page.locator('.ot-impact-low').count();
  console.log('✓ Impact distribution:');
  console.log('  HIGH:', highImpact);
  console.log('  MEDIUM:', mediumImpact);
  console.log('  LOW:', lowImpact);

  // 7. Ověř CSS proměnné (Optimaly branding)
  console.log('\n=== 7. CSS PROMĚNNÉ (BRANDING) ===');
  const cssVars = await page.evaluate(() => {
    const styles = getComputedStyle(document.documentElement);
    return {
      primary: styles.getPropertyValue('--ot-primary').trim(),
      success: styles.getPropertyValue('--ot-success').trim(),
      danger: styles.getPropertyValue('--ot-danger').trim(),
      warning: styles.getPropertyValue('--ot-warning').trim(),
      bgDark: styles.getPropertyValue('--ot-bg-dark').trim()
    };
  });

  console.log('✓ --ot-primary:', cssVars.primary, '(očekáván: #206bc4)');
  console.log('✓ --ot-success:', cssVars.success, '(očekáván: #2fb344)');
  console.log('✓ --ot-danger:', cssVars.danger, '(očekáván: #dc2626)');
  console.log('✓ --ot-warning:', cssVars.warning, '(očekáván: #f59e0b)');
  console.log('✓ --ot-bg-dark:', cssVars.bgDark, '(očekáván: #1e293b)');

  const brandingCorrect =
    cssVars.primary === '#206bc4' &&
    cssVars.success === '#2fb344' &&
    cssVars.danger === '#dc2626' &&
    cssVars.warning === '#f59e0b';

  console.log('\n✓ BRANDING OVĚŘENÍ:', brandingCorrect ? 'ÚSPĚCH ✓' : 'CHYBA ✗');

  // 8. Screenshot finální verze
  await page.screenshot({ path: 'data-verification-full.png', fullPage: true });
  console.log('\n=== Screenshot: data-verification-full.png ===');

  console.log('\n=== VŠECHNY DATA TESTY DOKONČENY ===');
  await browser.close();
})();
