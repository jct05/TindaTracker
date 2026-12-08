// Disable right-click context menu across all pages
document.addEventListener('contextmenu', function (e) {
    e.preventDefault();
});

// Block browser developer tools and inspect keyboard shortcuts
document.addEventListener('keydown', function (e) {
    const key = (e.key || '').toLowerCase();

    if (e.key === 'F12' || e.keyCode === 123) {
        e.preventDefault();
        return false;
    }

    if (e.ctrlKey && e.shiftKey && (key === 'i' || key === 'j' || key === 'c' || key === 'k')) {
        e.preventDefault();
        return false;
    }

    if (e.ctrlKey && (key === 'u' || key === 's')) {
        e.preventDefault();
        return false;
    }

    if (e.metaKey && e.altKey && (key === 'i' || key === 'j' || key === 'c' || key === 'u')) {
        e.preventDefault();
        return false;
    }

    if (e.metaKey && (key === 'u' || key === 's')) {
        e.preventDefault();
        return false;
    }
});