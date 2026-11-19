"use strict";

/* ESPORTIFY+ - Connexion intégrée au bandeau de navigation. */

document.addEventListener("DOMContentLoaded", () => {
    const trigger = document.getElementById("es-login-trigger");
    const panel = document.getElementById("es-login-panel");
    const closeButton = document.getElementById("es-login-close");
    const email = document.getElementById("es-login-email");
    const header = trigger?.closest(".es-header");

    if (!trigger || !panel || !closeButton || !header) {
        return;
    }

    function setLoginOpen(open, restoreFocus = false) {
        header.classList.toggle("login-open", open);
        panel.hidden = !open;
        trigger.setAttribute("aria-expanded", String(open));

        if (open) {
            email?.focus();
        } else if (restoreFocus) {
            trigger.focus();
        }
    }

    setLoginOpen(false);

    trigger.addEventListener("click", () => {
        setLoginOpen(panel.hidden, !panel.hidden);
    });

    closeButton.addEventListener("click", () => {
        setLoginOpen(false, true);
    });

    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && !panel.hidden) {
            setLoginOpen(false, true);
        }
    });

    // Un clic hors du panneau et de son déclencheur le referme.
    // Les clics dans le formulaire ne perturbent donc pas sa saisie.
    document.addEventListener("pointerdown", (event) => {
        if (panel.hidden) {
            return;
        }

        if (!panel.contains(event.target) &&
            !trigger.contains(event.target)) {
            setLoginOpen(false);
        }
    });
});