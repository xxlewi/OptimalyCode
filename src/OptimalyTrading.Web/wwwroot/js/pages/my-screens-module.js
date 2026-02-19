/**
 * my-screens-module.js
 * Inicializace My Screens stránky - toggle historie, toast notifikace, action buttons
 */

export function init() {
    try {
        setupHistoryToggle();
        bindActionButtons();
        highlightNewHits();
    } catch (error) {
        console.error('MyScreens init error:', error);
    }
}

/**
 * Nastavení toggle funkcionality pro historii
 * - Klik na tlačítko expanduje/collapsuje tabulku
 * - Mění ikonu chevron (down→up)
 * - Mění text tlačítka
 */
function setupHistoryToggle() {
    const toggleButton = document.querySelector('[data-toggle="history"]');
    if (!toggleButton) return;

    const historyTable = document.getElementById('history-table');
    if (!historyTable) return;

    toggleButton.addEventListener('click', function() {
        const isCollapsed = historyTable.classList.contains('d-none');

        if (isCollapsed) {
            historyTable.classList.remove('d-none');
            updateToggleButton(toggleButton, true);
        } else {
            historyTable.classList.add('d-none');
            updateToggleButton(toggleButton, false);
        }
    });
}

/**
 * Aktualizace vzhledu toggle tlačítka
 * @param {HTMLElement} button - Toggle tlačítko
 * @param {boolean} isExpanded - Stav (true = expandováno)
 */
function updateToggleButton(button, isExpanded) {
    const icon = button.querySelector('i');
    const textSpan = button.querySelector('span');

    if (icon) {
        icon.classList.toggle('ti-chevron-down', !isExpanded);
        icon.classList.toggle('ti-chevron-up', isExpanded);
    }

    if (textSpan) {
        const count = button.getAttribute('data-history-count') || '0';
        textSpan.textContent = isExpanded
            ? `Skrýt historii (${count})`
            : `Zobrazit historii (${count})`;
    }
}

/**
 * Zobrazení toast notifikace
 * @param {string} message - Zpráva k zobrazení
 * @param {string} type - Typ: 'success', 'error', 'info', 'warning'
 */
function showToast(message, type = 'info') {
    const toastContainer = document.getElementById('toast-container');
    if (!toastContainer) {
        console.warn('Toast container not found');
        return;
    }

    const toastId = `toast-${Date.now()}`;
    const iconClass = getToastIconClass(type);
    const bgClass = getToastBgClass(type);

    const toastHtml = `
        <div id="${toastId}" class="toast align-items-center text-white ${bgClass} border-0" role="alert" aria-live="assertive" aria-atomic="true">
            <div class="d-flex">
                <div class="toast-body">
                    <i class="${iconClass} me-2"></i>
                    ${escapeHtml(message)}
                </div>
                <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>
            </div>
        </div>
    `;

    toastContainer.insertAdjacentHTML('beforeend', toastHtml);

    const toastElement = document.getElementById(toastId);
    const bsToast = new bootstrap.Toast(toastElement, {
        autohide: true,
        delay: 3000
    });

    bsToast.show();

    toastElement.addEventListener('hidden.bs.toast', function() {
        toastElement.remove();
    });
}

/**
 * Získání ikony pro toast podle typu
 */
function getToastIconClass(type) {
    const icons = {
        success: 'ti ti-check',
        error: 'ti ti-alert-circle',
        warning: 'ti ti-alert-triangle',
        info: 'ti ti-info-circle'
    };
    return icons[type] || icons.info;
}

/**
 * Získání barvy pozadí pro toast podle typu
 */
function getToastBgClass(type) {
    const bgClasses = {
        success: 'bg-success',
        error: 'bg-danger',
        warning: 'bg-warning',
        info: 'bg-info'
    };
    return bgClasses[type] || bgClasses.info;
}

/**
 * Escape HTML pro prevenci XSS
 */
function escapeHtml(text) {
    const div = document.createElement('div');
    div.textContent = text;
    return div.innerHTML;
}

/**
 * Napojení event handlers na action tlačítka
 * - Detail = navigate
 * - Watchlist/Ignorovat = DotVVM StaticCommand + toast
 */
function bindActionButtons() {
    // Detail tlačítka - přímý navigate
    const detailButtons = document.querySelectorAll('[data-action="detail"]');
    detailButtons.forEach(button => {
        const ticker = button.getAttribute('data-ticker');
        if (!ticker) return;

        button.addEventListener('click', function(e) {
            // DotVVM binding se postará o navigation
            // Toto je pouze fallback pro případy bez bindingu
            if (!button.hasAttribute('onclick')) {
                window.location.href = `/InstrumentDetail?ticker=${encodeURIComponent(ticker)}`;
            }
        });
    });

    // Watchlist tlačítka - toast po úspěchu
    const watchlistButtons = document.querySelectorAll('[data-action="watchlist"]');
    watchlistButtons.forEach(button => {
        button.addEventListener('click', function(e) {
            const ticker = button.getAttribute('data-ticker');
            if (ticker) {
                // DotVVM StaticCommand se postará o logiku
                // Toast zobrazíme až po dokončení (Callback z ViewModelu)
                setTimeout(() => {
                    showToast(`${ticker} přidán do watchlistu`, 'success');
                }, 500);
            }
        });
    });

    // Ignorovat tlačítka - toast po úspěchu
    const ignoreButtons = document.querySelectorAll('[data-action="ignore"]');
    ignoreButtons.forEach(button => {
        button.addEventListener('click', function(e) {
            const ticker = button.getAttribute('data-ticker');
            if (ticker) {
                // DotVVM StaticCommand se postará o logiku
                setTimeout(() => {
                    showToast(`${ticker} ignorován`, 'info');
                }, 500);
            }
        });
    });
}

/**
 * Zvýraznění NEW badges s animací
 * - Subtle pulse animace
 * - Automatické fade po 3s
 */
function highlightNewHits() {
    const newBadges = document.querySelectorAll('.badge.new-hit');
    if (!newBadges.length) return;

    newBadges.forEach(badge => {
        // Přidat pulse animaci
        badge.style.animation = 'pulse-subtle 2s ease-in-out infinite';

        // Fade animace po 3s
        setTimeout(() => {
            badge.style.animation = 'fade-in 0.5s ease-in';
            badge.style.opacity = '0.8';
        }, 3000);
    });

    // Přidat CSS animace do DOM (pokud ještě neexistují)
    injectPulseAnimation();
}

/**
 * Injektuje CSS animace do DOM
 */
function injectPulseAnimation() {
    const styleId = 'my-screens-animations';
    if (document.getElementById(styleId)) return;

    const style = document.createElement('style');
    style.id = styleId;
    style.textContent = `
        @keyframes pulse-subtle {
            0%, 100% {
                opacity: 1;
                transform: scale(1);
            }
            50% {
                opacity: 0.85;
                transform: scale(1.05);
            }
        }

        @keyframes fade-in {
            from {
                opacity: 1;
            }
            to {
                opacity: 0.8;
            }
        }
    `;
    document.head.appendChild(style);
}

// ES6 default export pro chart-bridge
export default {
    init
};

// Backward compatibility s přímým window objektem
if (typeof window !== 'undefined') {
    window.MyScreensModule = {
        init,
        showToast // Export pro volání z ViewModelu
    };
}
