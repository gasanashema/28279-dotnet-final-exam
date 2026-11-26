(function () {
    const sidebar = document.getElementById('stSidebar');
    const backdrop = document.getElementById('stSidebarBackdrop');
    const toggleBtn = document.getElementById('stSidebarToggle');
    const closeBtn = document.getElementById('stSidebarClose');

    function setSidebar(open) {
        if (!sidebar || !backdrop) return;
        sidebar.classList.toggle('open', open);
        backdrop.classList.toggle('open', open);
    }

    toggleBtn?.addEventListener('click', () => setSidebar(true));
    closeBtn?.addEventListener('click', () => setSidebar(false));
    backdrop?.addEventListener('click', () => setSidebar(false));

    // Ctrl+K / Cmd+K focus shortcut for header search input
    document.addEventListener('keydown', (e) => {
        if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
            const searchInput = document.getElementById('stGlobalSearch');
            if (searchInput) {
                e.preventDefault();
                searchInput.focus();
            }
        }
    });
})();
