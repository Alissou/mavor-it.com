document.addEventListener("click", function (event) {
    if (event.target.closest("#admin-theme-toggle")) {
        var isDark = document.documentElement.classList.toggle("dark");
        localStorage.setItem("theme", isDark ? "dark" : "light");
    }
});
