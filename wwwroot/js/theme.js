window.themeInterop = {
    get: function () {
        return document.documentElement.getAttribute('data-theme') || 'light';
    },
    set: function (theme) {
        document.documentElement.setAttribute('data-theme', theme);
        try { localStorage.setItem('theme', theme); } catch (e) { }
    },
    toggle: function () {
        var next = window.themeInterop.get() === 'dark' ? 'light' : 'dark';
        window.themeInterop.set(next);
        return next;
    }
};