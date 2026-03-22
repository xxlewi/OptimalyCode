const formatters = {
  formatPrice(value, decimals = 2) {
    const formatted = value.toFixed(decimals);
    return formatted.replace(/\B(?=(\d{3})+(?!\d))/g, ',');
  },

  formatPercent(value, decimals = 2, includeSign = true) {
    const sign = value > 0 && includeSign ? '+' : '';
    return `${sign}${value.toFixed(decimals)}%`;
  },

  formatPriceRange(low, high) {
    return `${this.formatPrice(low)} - ${this.formatPrice(high)}`;
  },

  formatEarningsDate(dateStr) {
    const date = new Date(dateStr);
    const day = date.getDate();
    const month = date.getMonth() + 1;
    const dayNames = ['Ne', 'Po', 'Út', 'St', 'Čt', 'Pá', 'So'];
    const dayName = dayNames[date.getDay()];
    return `${day}.${month} (${dayName})`;
  },

  formatTiming(timing) {
    const mapping = {
      'Pre-open': 'Před open',
      'After-close': 'Po závěrce'
    };
    return mapping[timing] || timing;
  }
};

export default formatters;