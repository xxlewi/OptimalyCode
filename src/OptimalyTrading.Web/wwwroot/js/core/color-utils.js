/**
 * Color utilities pro dynamické barvení hodnot (price changes, heatmapy)
 * Pure functions bez side effects
 */

/**
 * Vrátí CSS color variable pro změnu hodnoty
 * @param {number} value - Hodnota k vyhodnocení (může být null/undefined)
 * @param {boolean} isInverse - Inverzní logika (např. VIX - pokles je dobrý)
 * @returns {string} CSS variable (--ot-success nebo --ot-danger)
 */
export function getChangeColor(value, isInverse = false) {
    if (value == null || value === 0) {
        return 'var(--ot-secondary)';
    }

    const isPositive = value > 0;

    if (isInverse) {
        return isPositive ? 'var(--ot-danger)' : 'var(--ot-success)';
    }

    return isPositive ? 'var(--ot-success)' : 'var(--ot-danger)';
}

/**
 * Interpolace mezi dvěma barvami
 * @param {string} color1 - Hex barva (např. '#ff0000')
 * @param {string} color2 - Hex barva (např. '#00ff00')
 * @param {number} factor - Faktor interpolace 0-1
 * @returns {string} Hex barva
 */
export function interpolateColor(color1, color2, factor) {
    factor = Math.max(0, Math.min(1, factor));

    const c1 = hexToRgb(color1);
    const c2 = hexToRgb(color2);

    if (!c1 || !c2) {
        return color1;
    }

    const r = Math.round(c1.r + (c2.r - c1.r) * factor);
    const g = Math.round(c1.g + (c2.g - c1.g) * factor);
    const b = Math.round(c1.b + (c2.b - c1.b) * factor);

    return rgbToHex(r, g, b);
}

/**
 * Generuje barvu pro heatmapu (korelace, relativní síla)
 * @param {number} value - Hodnota k vyhodnocení
 * @param {number} min - Minimální hodnota (červená)
 * @param {number} max - Maximální hodnota (zelená)
 * @returns {string} Hex barva
 */
export function getHeatmapColor(value, min = -1, max = 1) {
    if (value == null) {
        return '#e5e7eb';
    }

    const normalizedValue = (value - min) / (max - min);
    const factor = Math.max(0, Math.min(1, normalizedValue));

    const redColor = '#dc2626';
    const whiteColor = '#ffffff';
    const greenColor = '#2fb344';

    if (factor < 0.5) {
        return interpolateColor(redColor, whiteColor, factor * 2);
    } else {
        return interpolateColor(whiteColor, greenColor, (factor - 0.5) * 2);
    }
}

/**
 * Konverze RGB na hex
 * @param {number} r - Red (0-255)
 * @param {number} g - Green (0-255)
 * @param {number} b - Blue (0-255)
 * @returns {string} Hex barva (např. '#ff0000')
 */
export function rgbToHex(r, g, b) {
    const toHex = (n) => {
        const hex = Math.max(0, Math.min(255, Math.round(n))).toString(16);
        return hex.length === 1 ? '0' + hex : hex;
    };

    return '#' + toHex(r) + toHex(g) + toHex(b);
}

/**
 * Konverze hex na RGB (helper pro interpolaci)
 * @param {string} hex - Hex barva (např. '#ff0000' nebo 'ff0000')
 * @returns {{r: number, g: number, b: number}|null}
 */
function hexToRgb(hex) {
    const result = /^#?([a-f\d]{2})([a-f\d]{2})([a-f\d]{2})$/i.exec(hex);
    return result ? {
        r: parseInt(result[1], 16),
        g: parseInt(result[2], 16),
        b: parseInt(result[3], 16)
    } : null;
}
