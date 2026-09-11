document.addEventListener("click", function (event) {
    if (event.target.closest("#admin-theme-toggle")) {
        var isDark = document.documentElement.classList.toggle("dark");
        localStorage.setItem("theme", isDark ? "dark" : "light");
    }
});

(function () {
    var searchInput = document.getElementById("user-search");
    var roleFilter = document.getElementById("filter-role");
    var confirmedFilter = document.getElementById("filter-confirmed");
    var rowsBody = document.getElementById("user-rows");
    var noMatchesRow = document.getElementById("no-matches-row");
    var countEl = document.getElementById("user-count");
    if (!searchInput || !rowsBody) return;

    function applyFilters() {
        var query = searchInput.value.trim().toLowerCase();
        var role = roleFilter.value;
        var confirmed = confirmedFilter.value;
        var rows = rowsBody.querySelectorAll("tr[data-search]");
        var visible = 0;

        rows.forEach(function (row) {
            var matchesQuery = !query || row.dataset.search.indexOf(query) !== -1;
            var matchesRole = !role || row.dataset.role === role;
            var matchesConfirmed = !confirmed || row.dataset.confirmed === confirmed;
            var show = matchesQuery && matchesRole && matchesConfirmed;
            row.hidden = !show;
            if (show) visible++;
        });

        if (noMatchesRow) {
            noMatchesRow.hidden = visible !== 0 || rows.length === 0;
        }

        if (countEl) {
            var total = parseInt(countEl.dataset.total || "0", 10);
            var filtered = query || role || confirmed;
            countEl.textContent = filtered
                ? visible + " / " + total + " utilisateur" + (total > 1 ? "s" : "")
                : total + " utilisateur" + (total > 1 ? "s" : "");
        }
    }

    searchInput.addEventListener("input", applyFilters);
    roleFilter.addEventListener("change", applyFilters);
    confirmedFilter.addEventListener("change", applyFilters);
})();
