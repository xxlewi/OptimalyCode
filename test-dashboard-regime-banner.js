const { chromium } = require('playwright');

(async () => {
  const browser = await chromium.launch({ headless: false });
  const page = await browser.newPage();

  console.log('=== TEST REGIME BANNER PODLE PROPOSALU ===\n');
  await page.goto('http://localhost:5083');
  await page.waitForLoadState('networkidle');

  // 1. Základní viditelnost
  console.log('=== 1. ZÁKLADNÍ VIDITELNOST ===');
  const banner = await page.locator('.regime-banner').first();
  const visible = await banner.isVisible();
  console.log('✓ Regime banner viditelný:', visible);

  // 2. Ověř třídy pro RISK-ON
  console.log('\n=== 2. CSS TŘÍDY PRO REŽIM ===');
  const classes = await banner.getAttribute('class');
  console.log('Třídy banneru:', classes);

  const hasRiskOn = classes?.includes('regime-risk-on');
  const hasRiskOff = classes?.includes('regime-risk-off');
  const hasNeutral = classes?.includes('regime-neutral');

  console.log('✓ regime-risk-on:', hasRiskOn);
  console.log('✓ regime-risk-off:', hasRiskOff);
  console.log('✓ regime-neutral:', hasNeutral);

  const correctRegime = hasRiskOn && !hasRiskOff && !hasNeutral;
  console.log('\n✓ Správný režim (RISK-ON):', correctRegime);

  // 3. Ověř barvu pozadí (zelený gradient pro RISK-ON)
  console.log('\n=== 3. BARVA POZADÍ ===');
  const bgColor = await banner.evaluate(el => {
    const styles = window.getComputedStyle(el);
    return styles.background || styles.backgroundColor;
  });
  console.log('Background:', bgColor.substring(0, 100));

  const isGreenGradient = bgColor.includes('47, 179, 68') || bgColor.includes('#2fb344'); // --ot-success
  console.log('✓ Zelený gradient pro RISK-ON:', isGreenGradient);

  // 4. Ověř text režimu
  console.log('\n=== 4. TEXT REŽIMU ===');
  const regimeTypeText = await page.locator('.regime-type-badge span').filter({ hasText: 'RISK-ON' }).textContent().catch(() => null);
  console.log('✓ Regime type text:', regimeTypeText?.trim());

  const correctText = regimeTypeText?.includes('RISK-ON');
  console.log('✓ Obsahuje "RISK-ON":', correctText);

  // 5. Ověř VIX metriku
  console.log('\n=== 5. VIX METRIKA ===');
  const vixMetric = await page.locator('.regime-metric-link[href*="VIX"]').first();
  const vixVisible = await vixMetric.isVisible();
  console.log('✓ VIX metrika viditelná:', vixVisible);

  if (vixVisible) {
    const vixLabel = await vixMetric.locator('.regime-metric-label').textContent();
    const vixValue = await vixMetric.locator('.regime-metric-value').textContent();
    const vixChange = await vixMetric.locator('.regime-metric-change').textContent();

    console.log('  Label:', vixLabel?.trim());
    console.log('  Value:', vixValue?.trim());
    console.log('  Change:', vixChange?.trim());

    // Ověř ikonu trending
    const hasTrendingIcon = await vixMetric.locator('.ti').count() > 0;
    console.log('  ✓ Má trending ikonu:', hasTrendingIcon);
  }

  // 6. Ověř SPY metriku
  console.log('\n=== 6. SPY METRIKA ===');
  const spyMetric = await page.locator('.regime-metric-link[href*="SPY"]').first();
  const spyVisible = await spyMetric.isVisible();
  console.log('✓ SPY metrika viditelná:', spyVisible);

  if (spyVisible) {
    const spyLabel = await spyMetric.locator('.regime-metric-label').textContent();
    const spyValue = await spyMetric.locator('.regime-metric-value').textContent();
    const spyChange = await spyMetric.locator('.regime-metric-change').textContent();

    console.log('  Label:', spyLabel?.trim());
    console.log('  Value:', spyValue?.trim());
    console.log('  Change:', spyChange?.trim());
  }

  // 7. Ověř DXY metriku
  console.log('\n=== 7. DXY METRIKA ===');
  const dxyMetric = await page.locator('.regime-metric-link[href*="DXY"]').first();
  const dxyVisible = await dxyMetric.isVisible();
  console.log('✓ DXY metrika viditelná:', dxyVisible);

  if (dxyVisible) {
    const dxyLabel = await dxyMetric.locator('.regime-metric-label').textContent();
    const dxyValue = await dxyMetric.locator('.regime-metric-value').textContent();
    const dxyChange = await dxyMetric.locator('.regime-metric-change').textContent();

    console.log('  Label:', dxyLabel?.trim());
    console.log('  Value:', dxyValue?.trim());
    console.log('  Change:', dxyChange?.trim());
  }

  // 8. Test kliknutí na VIX link
  console.log('\n=== 8. TEST KLIKNUTÍ NA VIX ===');
  await vixMetric.click();
  await page.waitForTimeout(1000);

  const urlAfterClick = page.url();
  console.log('URL po kliknutí:', urlAfterClick);

  const correctNavigation = urlAfterClick.includes('InstrumentDetail') && urlAfterClick.includes('Ticker=VIX');
  console.log('✓ Navigace na InstrumentDetail?Ticker=VIX:', correctNavigation);

  // Screenshot detail stránky
  await page.screenshot({ path: 'regime-banner-vix-detail.png', fullPage: true });

  // Vrátit se zpět
  await page.goto('http://localhost:5083');
  await page.waitForLoadState('networkidle');

  // 9. Screenshot banneru
  console.log('\n=== 9. SCREENSHOT BANNERU ===');
  await banner.screenshot({ path: 'regime-banner-detail.png' });
  console.log('Screenshot: regime-banner-detail.png');

  // 10. Finální verdikt
  console.log('\n=== FINÁLNÍ VERDIKT ===');
  const allPassed =
    visible &&
    correctRegime &&
    isGreenGradient &&
    correctText &&
    vixVisible &&
    spyVisible &&
    dxyVisible &&
    correctNavigation;

  console.log('RegimeBanner podle proposalu:', allPassed ? 'ÚSPĚCH ✓' : 'ČÁSTEČNÝ ÚSPĚCH');

  await browser.close();
})();
