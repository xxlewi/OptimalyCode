const { chromium } = require('playwright');

(async () => {
  const browser = await chromium.launch({ headless: false });
  const page = await browser.newPage();

  console.log('=== TEST LAYOUTU PODLE PROPOSALU ===\n');
  await page.goto('http://localhost:5083');
  await page.waitForLoadState('networkidle');

  // 1. Ověř že je Dashboard defaultní stránka
  console.log('=== 1. DEFAULTNÍ STRÁNKA ===');
  const url = page.url();
  console.log('URL:', url);
  const isDashboard = url === 'http://localhost:5083/' || url.endsWith('/Dashboard');
  console.log('✓ Dashboard je defaultní stránka:', isDashboard);

  const pageTitle = await page.locator('#dashboard-page-title').textContent();
  console.log('✓ Page title:', pageTitle?.trim());

  // 2. Ověř informační hierarchii (shora dolů)
  console.log('\n=== 2. INFORMAČNÍ HIERARCHIE (SHORA DOLŮ) ===');

  // Získej Y pozice všech sekcí
  const regimeBannerY = await page.locator('.regime-banner').first().boundingBox().then(b => b?.y ?? 0);
  const alertsStripY = await page.locator('#alerts-strip').boundingBox().then(b => b?.y ?? 9999).catch(() => 9999);
  const signalsSectionY = await page.locator('#signals-section').boundingBox().then(b => b?.y ?? 0);
  const sectorsSectionY = await page.locator('#sectors-section').boundingBox().then(b => b?.y ?? 0);
  const eventsSectionY = await page.locator('#events-section').boundingBox().then(b => b?.y ?? 0);

  console.log('Pozice Y (px od horního okraje):');
  console.log('  [A] Tržní režim banner:', regimeBannerY);
  console.log('  [B] Alerty strip:', alertsStripY);
  console.log('  [C] Signály section:', signalsSectionY);
  console.log('  [D] Sektory section:', sectorsSectionY);
  console.log('  [E] Události section:', eventsSectionY);

  // Ověř správné pořadí
  const correctOrder =
    regimeBannerY < alertsStripY &&
    alertsStripY < signalsSectionY &&
    signalsSectionY < eventsSectionY;

  console.log('\n✓ Pořadí sekcí (Banner → Alerty → Signály/Sektory → Události):', correctOrder);

  // 3. Ověř layout 2/3 + 1/3 (col-lg-8 + col-lg-4)
  console.log('\n=== 3. LAYOUT 2/3 + 1/3 (SIGNÁLY vs SEKTORY) ===');

  const signalsSection = await page.locator('#signals-section').boundingBox();
  const sectorsSection = await page.locator('#sectors-section').boundingBox();

  console.log('Signály sekce (col-lg-8):');
  console.log('  Width:', signalsSection?.width);
  console.log('  X:', signalsSection?.x);

  console.log('Sektory sekce (col-lg-4):');
  console.log('  Width:', sectorsSection?.width);
  console.log('  X:', sectorsSection?.x);

  // Ověř že Sektory jsou napravo od Signálů (vyšší X pozice)
  const sectorsOnRight = (sectorsSection?.x ?? 0) > (signalsSection?.x ?? 0);
  console.log('\n✓ Sektory jsou napravo od Signálů:', sectorsOnRight);

  // Ověř že Signály jsou přibližně 2x širší než Sektory
  const widthRatio = (signalsSection?.width ?? 1) / (sectorsSection?.width ?? 1);
  const correctRatio = widthRatio >= 1.8 && widthRatio <= 2.2;
  console.log('✓ Width ratio (Signály / Sektory):', widthRatio.toFixed(2), '(očekáván: ~2.0)');
  console.log('✓ Správný poměr šířek (2/3 vs 1/3):', correctRatio);

  // 4. Ověř plnou šířku sekcí (Banner, Alerty, Události)
  console.log('\n=== 4. PLNÁ ŠÍŘKA SEKCÍ ===');

  const regimeBannerWidth = await page.locator('.regime-banner').first().boundingBox().then(b => b?.width ?? 0);
  const eventsCardWidth = await page.locator('#events-card').boundingBox().then(b => b?.width ?? 0);

  console.log('Tržní režim banner width:', regimeBannerWidth);
  console.log('Události card width:', eventsCardWidth);

  // Porovnej s viewportem
  const viewport = page.viewportSize();
  const viewportWidth = viewport?.width ?? 1280;
  console.log('Viewport width:', viewportWidth);

  const bannerFullWidth = regimeBannerWidth >= viewportWidth * 0.95; // 95%+ = full width
  const eventsFullWidth = eventsCardWidth >= viewportWidth * 0.95;

  console.log('\n✓ Banner má plnou šířku:', bannerFullWidth);
  console.log('✓ Události mají plnou šířku:', eventsFullWidth);

  // 5. Ověř viditelnost komponent podle proposalu
  console.log('\n=== 5. VIDITELNOST KOMPONENT ===');

  const hasRegimeBanner = await page.locator('.regime-banner').isVisible();
  const hasAlertsStrip = await page.locator('#alerts-strip').isVisible();
  const hasSignalsCard = await page.locator('#signals-section').isVisible();
  const hasSectorsCard = await page.locator('#sectors-section').isVisible();
  const hasEventsCard = await page.locator('#events-section').isVisible();

  console.log('✓ [A] Tržní režim banner:', hasRegimeBanner);
  console.log('✓ [B] Alerty strip:', hasAlertsStrip, '(podmíněně - jen když UnreadAlertCount > 0)');
  console.log('✓ [C] Signály card:', hasSignalsCard);
  console.log('✓ [D] Sektory card:', hasSectorsCard);
  console.log('✓ [E] Události card:', hasEventsCard);

  const allVisible = hasRegimeBanner && hasSignalsCard && hasSectorsCard && hasEventsCard;
  console.log('\n✓ Všechny povinné komponenty viditelné:', allVisible);

  // 6. Screenshot s layoutem
  await page.screenshot({ path: 'layout-verification-full.png', fullPage: true });
  console.log('\n=== Screenshot: layout-verification-full.png ===');

  // 7. Screenshot pouze hlavní části (bez scrollování)
  await page.screenshot({ path: 'layout-verification-above-fold.png' });
  console.log('=== Screenshot: layout-verification-above-fold.png ===');

  // 8. Finální verdikt
  console.log('\n=== FINÁLNÍ VERDIKT ===');
  const layoutPasses =
    isDashboard &&
    correctOrder &&
    sectorsOnRight &&
    correctRatio &&
    allVisible;

  console.log('Layout podle proposalu:', layoutPasses ? 'ÚSPĚCH ✓' : 'CHYBA ✗');

  await browser.close();
})();
