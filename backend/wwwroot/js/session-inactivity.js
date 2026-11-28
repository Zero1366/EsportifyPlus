
(() => {
    "use strict";

    const token = document.querySelector(
        '#session-activity-token input[name="__RequestVerificationToken"]'
    );

    if (!token) return;

    let lastSent = 0;
    let pending = false;
    let expired = false;
    let timer;

    function redirectToLogin() {
        if (expired) return;

        expired = true;
        clearTimeout(timer);
        window.location.replace("/Connexion");
    }

    function scheduleCheck(seconds) {
        clearTimeout(timer);

        timer = window.setTimeout(
            checkSession,
            Math.max(1000, seconds * 1000 + 500)
        );
    }

    async function checkSession() {
        if (expired) return;

        try {
            const response = await fetch("/session/status", {
                method: "GET",
                credentials: "same-origin",
                cache: "no-store"
            });

            if (response.status === 401) {
                redirectToLogin();
                return;
            }

            if (response.ok) {
                const result = await response.json();
                scheduleCheck(result.seconds);
            } else {
                scheduleCheck(15);
            }
        } catch {
            scheduleCheck(15);
        }
    }

    async function registerActivity(event) {
        if (!event.isTrusted || expired || pending) return;
        if (document.visibilityState !== "visible") return;

        const now = Date.now();

        // Limiter les renouvellements reseau.
        if (now - lastSent < 15000) return;

        lastSent = now;
        pending = true;

        try {
            const response = await fetch("/session/activity", {
                method: "POST",
                credentials: "same-origin",
                cache: "no-store",
                keepalive: true,
                headers: {
                    "X-CSRF-TOKEN": token.value
                }
            });

            if (response.status === 401) {
                redirectToLogin();
                return;
            }

            if (response.ok) {
                const result = await response.json();
                scheduleCheck(result.seconds);
            }
        } catch {
            // Le serveur conserve le controle de l'expiration.
        } finally {
            pending = false;
        }
    }

    for (const event of [
        "pointerdown",
        "pointermove",
        "keydown",
        "input",
        "wheel",
        "touchstart"
    ]) {
        document.addEventListener(
            event,
            registerActivity,
            { passive: true }
        );
    }

    document.addEventListener("visibilitychange", () => {
        if (document.visibilityState === "visible") {
            checkSession();
        }
    });

    window.addEventListener("pageshow", checkSession);
    window.addEventListener("focus", checkSession);

    checkSession();
})();
