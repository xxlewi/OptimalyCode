#!/usr/bin/env node
import { chromium } from 'playwright';

const BASE_URL = 'http://localhost:5083';

async function testAlertInteraction() {
  const browser = await chromium.launch({ headless: false });
  const context = await browser.newContext({ viewport: { width: 1920, height: 1080 } });
  const page = await context.newPage();

  try {
    console.log('\n=== BONUS TEST: Interakce s alertem ===\n');

    await page.goto(BASE_URL);
    await page.waitForLoadState('networkidle');
    await page.waitForTimeout(1000);

    // Screenshot před interakcí
    await page.screenshot({ path: '/tmp/alert-before.png' });

    // Zjistit počet nepřečtených před
    const alertBadge = await page.locator('.badge:has-text("nepřečtené")').first();
    const isBadgeVisible = await alertBadge.isVisible().catch(() => false);

    if (!isBadgeVisible) {
      console.log('❌ Alert strip není zobrazen - možná už nejsou nepřečtené alerty');
      await browser.close();
      return;
    }

    const badgeTextBefore = await alertBadge.textContent();
    console.log('📊 Nepřečtené před:', badgeTextBefore);

    // Počkat na tlačítko "Přečíst"
    await page.waitForTimeout(500);

    // Najít tlačítko pomocí různých selektorů
    let readButton = await page.locator('button:has-text("Přečíst")').first();
    let isButtonVisible = await readButton.isVisible({ timeout: 2000 }).catch(() => false);

    if (!isButtonVisible) {
      // Zkusit alternativní selektory
      readButton = await page.locator('input[value="Přečíst"]').first();
      isButtonVisible = await readButton.isVisible({ timeout: 2000 }).catch(() => false);
    }

    if (!isButtonVisible) {
      // Zkusit DotVVM postback button
      readButton = await page.locator('[data-bind*="Přečíst"], [onclick*="command"]').first();
      isButtonVisible = await readButton.isVisible({ timeout: 2000 }).catch(() => false);
    }

    console.log('🔍 Tlačítko Přečíst nalezeno:', isButtonVisible);

    if (!isButtonVisible) {
      // Vypsat DOM strukturu alerts-strip pro debugging
      const alertsHtml = await page.locator('#alerts-strip').innerHTML().catch(() => 'N/A');
      console.log('\n📋 Alerts strip HTML:\n', alertsHtml.substring(0, 500));
      console.log('\n❌ Tlačítko "Přečíst" nebylo nalezeno v DOM');
      await browser.close();
      return;
    }

    // Kliknout na tlačítko
    console.log('👆 Klikám na tlačítko Přečíst...');
    await readButton.click();

    // Počkat na DotVVM postback
    await page.waitForTimeout(2000);
    await page.waitForLoadState('networkidle');

    // Screenshot po interakci
    await page.screenshot({ path: '/tmp/alert-after.png' });

    // Zkontrolovat změnu
    const isBadgeVisibleAfter = await alertBadge.isVisible({ timeout: 2000 }).catch(() => false);

    if (isBadgeVisibleAfter) {
      const badgeTextAfter = await alertBadge.textContent();
      console.log('📊 Nepřečtené po:', badgeTextAfter);

      if (badgeTextBefore !== badgeTextAfter) {
        console.log('\n✅ SUCCESS: Počet nepřečtených se změnil!');
      } else {
        console.log('\n⚠️  WARNING: Počet zůstal stejný (možná problém s postbackem)');
      }
    } else {
      console.log('\n✅ SUCCESS: Alert strip zmizel (všechny alerty přečtené)');
    }

    console.log('\n📸 Screenshoty:');
    console.log('  - /tmp/alert-before.png');
    console.log('  - /tmp/alert-after.png\n');

  } catch (error) {
    console.error('\n❌ ERROR:', error.message);
  } finally {
    await browser.close();
  }
}

testAlertInteraction().catch(console.error);
