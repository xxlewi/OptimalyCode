// formatters.js - Pure formatting utility functions
// SRP: Only formatting logic, no DOM manipulation, no business rules

/**
 * Format price with thousand separators
 * @param {number} value - Price value
 * @param {number} decimals - Number of decimal places (default: 2)
 * @returns {string} Formatted price (e.g., "1,234.56")
 */
export function formatPrice(value, decimals = 2) {
    if (value == null || isNaN(value)) {
        return '-';
    }
    return value.toLocaleString('en-US', {
        minimumFractionDigits: decimals,
        maximumFractionDigits: decimals
    });
}

/**
 * Format percentage with optional sign
 * @param {number} value - Percentage value
 * @param {number} decimals - Number of decimal places (default: 2)
 * @param {boolean} includeSign - Include +/- sign (default: true)
 * @returns {string} Formatted percentage (e.g., "+1.23%")
 */
export function formatPercent(value, decimals = 2, includeSign = true) {
    if (value == null || isNaN(value)) {
        return '-';
    }
    const sign = includeSign && value > 0 ? '+' : '';
    const formattedValue = value.toFixed(decimals);
    return `${sign}${formattedValue}%`;
}

/**
 * Format price range
 * @param {number} low - Low price
 * @param {number} high - High price
 * @returns {string} Formatted range (e.g., "1.0820 - 1.0875")
 */
export function formatPriceRange(low, high) {
    if (low == null || high == null || isNaN(low) || isNaN(high)) {
        return '-';
    }
    const decimals = low < 10 ? 4 : 2;
    return `${formatPrice(low, decimals)} - ${formatPrice(high, decimals)}`;
}

/**
 * Format earnings date with day name
 * @param {Date|string} date - Date object or ISO string
 * @returns {string} Formatted date (e.g., "18.2. (Út)")
 */
export function formatEarningsDate(date) {
    if (!date) {
        return '-';
    }
    const d = date instanceof Date ? date : new Date(date);
    if (isNaN(d.getTime())) {
        return '-';
    }
    const day = d.getDate();
    const month = d.getMonth() + 1;
    const dayNames = ['Ne', 'Po', 'Út', 'St', 'Čt', 'Pá', 'So'];
    const dayName = dayNames[d.getDay()];
    return `${day}.${month}. (${dayName})`;
}

/**
 * Format earnings timing
 * @param {string} timing - Timing value ('Pre-open', 'After-close', etc.)
 * @returns {string} Localized timing string
 */
export function formatTiming(timing) {
    if (!timing) {
        return '-';
    }
    const timingMap = {
        'Pre-open': 'Před open',
        'After-close': 'Po zavěrce',
        'During-market': 'Během obchodování'
    };
    return timingMap[timing] || timing;
}
