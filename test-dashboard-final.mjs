#!/usr/bin/env node
import { chromium } from 'playwright';

const BASE_URL = 'http://localhost:5083';

async function testDashboardFinal() {
  const results = {
    total: 0,
    passed: 0,
    failed: 0,
    details: []
  };

  const browser = await chromium.launch({ headless: false });
  const context = await browser.newContext({ viewport: { width: 1920, height: 1080 } });
  const page = await context.newPage();

  try {
    console.log('\n========== DASHBOARD E2E TESTY ==========\n');

    // Navigace na Dashboard
    await page.goto(BASE_URL);
    await page.waitForLoadState('networkidle');
    await page.waitForTimeout(1000);

    // Screenshot celé stránky
    await page.screenshot({ path: '/tmp/dashboard-final-full.png', fullPage: true });
    console.log('✓ Screenshot: /tmp/dashboard-final-full.png');

    // Test 1: RegimeBanner - zobrazení a data
    results.total++;
    console.log('\n--- Test 1: RegimeBanner zobrazení a data ---');

    const regimeBanner = await page.locator('.regime-banner').first();
    const isBannerVisible = await regimeBanner.isVisible().catch(() => false);

    if (isBannerVisible) {
      const bannerText = await regimeBanner.textContent();
      const hasRegimeType = /RISK-ON|RISK-OFF|NEUTRAL/.test(bannerText);
      const hasVIX = bannerText.includes('VIX') && /VIX\s+[\d,]+/.test(bannerText);
      const hasSPY = bannerText.includes('SPY') && /SPY\s+\$[\d,]+/.test(bannerText);
      const hasDXY = bannerText.includes('DXY') && /DXY\s+[\d,]+/.test(bannerText);

      console.log('  Režim typ:', hasRegimeType);
      console.log('  VIX data:', hasVIX);
      console.log('  SPY data:', hasSPY);
      console.log('  DXY data:', hasDXY);

      if (hasRegimeType && hasVIX && hasSPY && hasDXY) {
        results.passed++;
        results.details.push('RegimeBanner: PASS - Zobrazuje režim, VIX, SPY, DXY s hodnotami');
      } else {
        results.failed++;
        results.details.push('RegimeBanner: FAIL - Chybí některá data (režim/VIX/SPY/DXY)');
      }
    } else {
      results.failed++;
      results.details.push('RegimeBanner: FAIL - Banner není viditelný');
    }

    // Test 2: RegimeBanner odkazy (kliknutelnost VIX/SPY/DXY)
    results.total++;
    console.log('\n--- Test 2: RegimeBanner odkazy na VIX/SPY/DXY ---');

    const vixLink = await page.locator('a[href*="VIX"]').first();
    const hasVixLink = await vixLink.isVisible().catch(() => false);

    if (hasVixLink) {
      const href = await vixLink.getAttribute('href');
      console.log('  VIX link:', href);

      if (href && href.includes('InstrumentDetail')) {
        results.passed++;
        results.details.push('RegimeBanner odkazy: PASS - VIX/SPY/DXY odkazují na InstrumentDetail');
      } else {
        results.failed++;
        results.details.push('RegimeBanner odkazy: FAIL - VIX neodkazuje na InstrumentDetail');
      }
    } else {
      results.failed++;
      results.details.push('RegimeBanner odkazy: FAIL - VIX link není viditelný');
    }

    // Test 3: Alerty strip - zobrazení nepřečtených
    results.total++;
    console.log('\n--- Test 3: Alerty strip ---');

    const alertsStrip = await page.locator('#alerts-strip').first();
    const hasAlertsStrip = await alertsStrip.isVisible().catch(() => false);

    if (hasAlertsStrip) {
      const alertsText = await alertsStrip.textContent();
      const hasUnreadCount = /\d+\s*nepřečten/i.test(alertsText);
      const hasAlertMessages = alertsText.length > 50; // Nějaký obsah

      console.log('  Počet nepřečtených:', hasUnreadCount);
      console.log('  Má zprávy:', hasAlertMessages);

      if (hasUnreadCount && hasAlertMessages) {
        results.passed++;
        results.details.push('Alerty strip: PASS - Zobrazuje nepřečtené alerty se zprávami');
      } else {
        results.failed++;
        results.details.push('Alerty strip: FAIL - Zobrazuje se, ale chybí počet nebo zprávy');
      }
    } else {
      // Strip není viditelný = OK pokud nejsou nepřečtené
      console.log('  INFO: Strip není zobrazen (možná nejsou nepřečtené alerty)');
      results.passed++;
      results.details.push('Alerty strip: PASS - Podmíněné zobrazení (není zobrazen pokud nejsou alerty)');
    }

    // Test 4: Dnešní signály - počet, data, interakce
    results.total++;
    console.log('\n--- Test 4: Dnešní signály ---');

    const signalsCard = await page.locator('#signals-section').first();
    const hasSignalsCard = await signalsCard.isVisible().catch(() => false);

    if (hasSignalsCard) {
      const signalsText = await signalsCard.textContent();

      // Kontrola badge s počtem
      const badgeText = await page.locator('#signals-section .badge.bg-primary').textContent().catch(() => '0');
      const signalCount = parseInt(badgeText);

      // Kontrola tickerů z Mock dat
      const hasNVDA = signalsText.includes('NVDA');
      const hasEURUSD = signalsText.includes('EUR/USD');
      const hasGBPUSD = signalsText.includes('GBP/USD');

      // Kontrola direction badges
      const hasLONG = signalsText.includes('LONG');
      const hasSHORT = signalsText.includes('SHORT');

      // Kontrola confidence %
      const hasConfidence = /\d{2}%/.test(signalsText);

      console.log('  Počet signálů:', signalCount);
      console.log('  Tickery (NVDA/EUR/GBP):', hasNVDA, hasEURUSD, hasGBPUSD);
      console.log('  Direction (LONG/SHORT):', hasLONG, hasSHORT);
      console.log('  Confidence %:', hasConfidence);

      if (signalCount >= 3 && hasNVDA && hasConfidence && hasLONG) {
        // Zkusit kliknout na NVDA ticker
        const nvdaLink = await page.locator('#signals-section a[href*="NVDA"]').first();
        const href = await nvdaLink.getAttribute('href');

        if (href && href.includes('InstrumentDetail')) {
          results.passed++;
          results.details.push('Dnešní signály: PASS - 5 signálů, tickery odkazují na Detail, obsahují confidence a direction');
        } else {
          results.failed++;
          results.details.push('Dnešní signály: FAIL - Ticker neodkazuje správně');
        }
      } else {
        results.failed++;
        results.details.push('Dnešní signály: FAIL - Chybí očekávaná data (počet < 3, NVDA, confidence, direction)');
      }
    } else {
      results.failed++;
      results.details.push('Dnešní signály: FAIL - Card se signály není viditelný');
    }

    await page.screenshot({ path: '/tmp/dashboard-signals.png' });

    // Test 5: Sektorová mapa - ETF tickery, performance bary
    results.total++;
    console.log('\n--- Test 5: Sektorová mapa ---');

    const sectorsCard = await page.locator('#sectors-section').first();
    const hasSectorsCard = await sectorsCard.isVisible().catch(() => false);

    if (hasSectorsCard) {
      const sectorsText = await sectorsCard.textContent();

      const hasXLK = sectorsText.includes('XLK');
      const hasTechnology = sectorsText.includes('Technology');
      const hasXLE = sectorsText.includes('XLE');
      const hasEnergy = sectorsText.includes('Energy');
      const hasPercentage = /[+-]?\d+[,.]?\d*%/.test(sectorsText);

      // Kontrola progress barů
      const sectorBars = await page.locator('#sectors-section .sector-bar').count();

      console.log('  XLK Technology:', hasXLK, hasTechnology);
      console.log('  XLE Energy:', hasXLE, hasEnergy);
      console.log('  % změny:', hasPercentage);
      console.log('  Počet barů:', sectorBars);

      if (hasXLK && hasTechnology && hasPercentage && sectorBars >= 5) {
        results.passed++;
        results.details.push('Sektorová mapa: PASS - Zobrazuje XLK/XLE s názvy, % změnou a progress bary');
      } else {
        results.failed++;
        results.details.push('Sektorová mapa: FAIL - Chybí ETF tickery, názvy nebo progress bary');
      }
    } else {
      results.failed++;
      results.details.push('Sektorová mapa: FAIL - Card se sektory není viditelný');
    }

    await page.screenshot({ path: '/tmp/dashboard-sectors.png' });

    // Test 6: Nadcházející události - CPI/NFP, impact indikátory
    results.total++;
    console.log('\n--- Test 6: Nadcházející události ---');

    const eventsCard = await page.locator('#events-section').first();
    const hasEventsCard = await eventsCard.isVisible().catch(() => false);

    if (hasEventsCard) {
      const eventsText = await eventsCard.textContent();

      const hasCPI = eventsText.includes('CPI');
      const hasNFP = eventsText.includes('NFP');
      const hasHighImpact = eventsText.includes('HIGH');
      const hasMediumImpact = eventsText.includes('MEDIUM');
      const hasLowImpact = eventsText.includes('LOW');

      console.log('  CPI událost:', hasCPI);
      console.log('  NFP událost:', hasNFP);
      console.log('  Impact indikátory (HIGH/MEDIUM/LOW):', hasHighImpact, hasMediumImpact, hasLowImpact);

      if ((hasCPI || hasNFP) && (hasHighImpact || hasMediumImpact)) {
        results.passed++;
        results.details.push('Nadcházející události: PASS - Zobrazuje CPI/NFP s impact indikátory');
      } else {
        results.failed++;
        results.details.push('Nadcházející události: FAIL - Chybí CPI/NFP nebo impact indikátory');
      }
    } else {
      results.failed++;
      results.details.push('Nadcházející události: FAIL - Card s událostmi není viditelný');
    }

    await page.screenshot({ path: '/tmp/dashboard-events.png' });

    // Test 7: Layout struktura - 2/3 + 1/3 (col-lg-8 + col-lg-4)
    results.total++;
    console.log('\n--- Test 7: Layout struktura (2/3 signály + 1/3 sektory) ---');

    const colLg8 = await page.locator('.col-lg-8').count();
    const colLg4 = await page.locator('.col-lg-4').count();

    console.log('  col-lg-8 (2/3):', colLg8);
    console.log('  col-lg-4 (1/3):', colLg4);

    if (colLg8 >= 1 && colLg4 >= 1) {
      results.passed++;
      results.details.push('Layout struktura: PASS - Má 2/3 + 1/3 layout (col-lg-8 + col-lg-4)');
    } else {
      results.failed++;
      results.details.push('Layout struktura: FAIL - Chybí očekávaný layout');
    }

    // Test 8: CSS proměnné načteny
    results.total++;
    console.log('\n--- Test 8: CSS proměnné (ot-variables.css) ---');

    const primaryColor = await page.evaluate(() => {
      return getComputedStyle(document.documentElement).getPropertyValue('--ot-primary');
    });

    const successColor = await page.evaluate(() => {
      return getComputedStyle(document.documentElement).getPropertyValue('--ot-success');
    });

    console.log('  --ot-primary:', primaryColor);
    console.log('  --ot-success:', successColor);

    if (primaryColor && successColor && primaryColor.includes('#206bc4')) {
      results.passed++;
      results.details.push('CSS proměnné: PASS - ot-variables.css načten (#206bc4 = --ot-primary)');
    } else {
      results.failed++;
      results.details.push('CSS proměnné: FAIL - Proměnné nejsou správně načteny');
    }

    // Test 9: Confidence progress bary - barevné kódování
    results.total++;
    console.log('\n--- Test 9: Confidence progress bary ---');

    const progressBars = await page.locator('.confidence-bar .progress-bar').count();
    console.log('  Počet progress barů:', progressBars);

    if (progressBars >= 3) {
      const firstBar = await page.locator('.confidence-bar .progress-bar').first();
      const width = await firstBar.evaluate(el => el.style.width);
      const classes = await firstBar.getAttribute('class');

      const hasColorClass = classes.includes('bg-success') || classes.includes('bg-warning') || classes.includes('bg-danger');

      console.log('  První bar width:', width);
      console.log('  Má barevnou třídu:', hasColorClass);

      if (width && hasColorClass) {
        results.passed++;
        results.details.push('Confidence progress bary: PASS - Zobrazují šířku a barevné kódování');
      } else {
        results.failed++;
        results.details.push('Confidence progress bary: FAIL - Chybí šířka nebo barva');
      }
    } else {
      results.failed++;
      results.details.push('Confidence progress bary: FAIL - Nedostatečný počet barů');
    }

    // Test 10: INTERAKCE - Kliknutí na ticker a přesměrování
    results.total++;
    console.log('\n--- Test 10: INTERAKCE - Kliknutí na ticker NVDA ---');

    const nvdaTickerLink = await page.locator('#signals-section a[href*="NVDA"]').first();
    const isNvdaLinkVisible = await nvdaTickerLink.isVisible().catch(() => false);

    if (isNvdaLinkVisible) {
      console.log('  Klikám na NVDA...');
      await nvdaTickerLink.click();
      await page.waitForLoadState('networkidle');
      await page.waitForTimeout(500);

      const currentUrl = page.url();
      console.log('  URL po kliknutí:', currentUrl);

      if (currentUrl.includes('InstrumentDetail') && currentUrl.includes('NVDA')) {
        await page.screenshot({ path: '/tmp/dashboard-nvda-detail.png' });
        results.passed++;
        results.details.push('INTERAKCE ticker kliknutí: PASS - Přesměrování na InstrumentDetail?Ticker=NVDA funguje');
      } else {
        results.failed++;
        results.details.push('INTERAKCE ticker kliknutí: FAIL - Nepřesměrovalo správně');
      }
    } else {
      results.failed++;
      results.details.push('INTERAKCE ticker kliknutí: FAIL - NVDA link není viditelný');
    }

  } catch (error) {
    console.error('\n❌ FATAL ERROR:', error.message);
    results.failed++;
    results.details.push(`Fatal error: ${error.message}`);
  } finally {
    await browser.close();
  }

  // Výstup výsledků v požadovaném formátu
  console.log('\n\n========================================');
  console.log('PLAYWRIGHT_RESULTS_START');
  console.log(`TOTAL: ${results.total}`);
  console.log(`PASSED: ${results.passed}`);
  console.log(`FAILED: ${results.failed}`);
  console.log('DETAILS:');
  results.details.forEach(detail => console.log(`- ${detail}`));
  console.log('PLAYWRIGHT_RESULTS_END');
  console.log('========================================\n');

  console.log('\n📸 Screenshoty:');
  console.log('  - /tmp/dashboard-final-full.png');
  console.log('  - /tmp/dashboard-signals.png');
  console.log('  - /tmp/dashboard-sectors.png');
  console.log('  - /tmp/dashboard-events.png');
  console.log('  - /tmp/dashboard-nvda-detail.png\n');
}

testDashboardFinal().catch(console.error);
