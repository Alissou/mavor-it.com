// Délégation d'événements sur `document` : les écouteurs restent actifs même
// quand Blazor re-rend une partie du DOM lors d'une navigation côté client
// (le layout persiste, mais le contenu de chaque page est recréé).

// ----- Ancres (#services, #contact...) -----
// Blazor scrolle la page en haut après chaque navigation qu'il traite
// lui-même (y compris une simple ancre sur la page déjà affichée), ce qui
// écrase tout défilement qu'on ferait après coup. Pour une ancre qui reste
// sur la même page, on intercepte donc le clic en phase de capture — avant
// que le routeur de Blazor ne le voie — et on gère nous-mêmes l'historique
// et le défilement. Pour une ancre vers une autre page, on laisse Blazor
// naviguer, puis on défile une fois la page arrivée.
document.addEventListener("click", function (event) {
    const anchor = event.target.closest("a[href*='#']");
    if (!anchor) return;

    const url = new URL(anchor.href, window.location.origin);
    if (!url.hash || url.hash.length <= 1) return;

    if (url.pathname === window.location.pathname) {
        event.preventDefault();
        event.stopImmediatePropagation();
        history.pushState(null, "", url.hash);
        scrollToHashWhenReady(url.hash);
    } else {
        scrollToHashWhenReady(url.hash);
    }
}, true);

document.addEventListener("click", function (event) {
    // ----- Thème clair / sombre -----
    if (event.target.closest("#theme-toggle")) {
        const isDark = document.documentElement.classList.toggle("dark");
        localStorage.setItem("theme", isDark ? "dark" : "light");
        return;
    }

    // ----- Menu mobile : ouverture/fermeture -----
    const menuToggle = event.target.closest("#menu-toggle");
    if (menuToggle) {
        const mobileMenu = document.getElementById("mobile-menu");
        if (mobileMenu) {
            mobileMenu.classList.toggle("hidden");
            const icon = menuToggle.querySelector("i");
            icon.classList.toggle("fa-bars");
            icon.classList.toggle("fa-xmark");
        }
        return;
    }

    // ----- Menu mobile : fermeture après un clic sur un lien -----
    if (event.target.closest("#mobile-menu a")) {
        const mobileMenu = document.getElementById("mobile-menu");
        if (mobileMenu) {
            mobileMenu.classList.add("hidden");
            const icon = document.querySelector("#menu-toggle i");
            if (icon) {
                icon.classList.add("fa-bars");
                icon.classList.remove("fa-xmark");
            }
        }
    }
});

// ----- Formulaire de contact (pas de backend : ouvre la messagerie) -----
document.addEventListener("submit", function (event) {
    const form = event.target.closest("#contactForm");
    if (!form) return;

    event.preventDefault();
    const name = form.querySelector("#name").value.trim();
    const email = form.querySelector("#email").value.trim();
    const message = form.querySelector("#message").value.trim();

    const subject = encodeURIComponent("Nouveau message depuis mavor-it.com — " + name);
    const body = encodeURIComponent(message + "\n\n---\nEmail : " + email);

    window.location.href = "mailto:messan.monti@gmail.com?subject=" + subject + "&body=" + body;
});

function scrollToHashWhenReady(hash, attempt) {
    attempt = attempt || 0;
    const target = document.querySelector(hash);
    if (target) {
        target.scrollIntoView({ behavior: "smooth", block: "start" });
    } else if (attempt < 40) {
        // La page (rendue par Blazor) n'est peut-être pas encore arrivée : on
        // retente pendant 2 secondes maximum.
        setTimeout(function () { scrollToHashWhenReady(hash, attempt + 1); }, 50);
    }
}
