"use strict";

/* ESPORTIFY+ — Navigation et confort de lecture.
   Application instantanée, conservation uniquement sur consentement. */
(() => {
    const root = document.documentElement;
    const keys = {
        remember: "esportify-reading-remember",
        zoom: "esportify-text-size",
        size: "esportify-reading-size",
        bold: "esportify-reading-bold",
        warm: "esportify-reading-warm",
        contrast: "esportify-reading-contrast"
    };
    const sizes = ["normal", "comfort", "large"];
    const labels = { normal: "Normale", comfort: "Confort", large: "Grande" };
    const state = { remember: false, zoom: false, size: "normal", bold: false, warm: false, contrast: false };
    let confirmationTimer = null;

    function readValue(key) {
        try { return localStorage.getItem(key); }
        catch { return null; }
    }

    function writeValue(key, value) {
        try { localStorage.setItem(key, value); }
        catch { /* Le navigateur peut refuser le stockage. */ }
    }

    function eraseValue(key) {
        try { localStorage.removeItem(key); }
        catch { /* Le navigateur peut refuser le stockage. */ }
    }

    function eraseSavedSettings() {
        Object.values(keys).forEach(eraseValue);
    }

    function loadSettings() {
        state.remember = readValue(keys.remember) === "true";
        if (!state.remember) {
            eraseSavedSettings();
            return;
        }
        state.zoom = readValue(keys.zoom) === "true";
        state.bold = readValue(keys.bold) === "true";
        state.warm = readValue(keys.warm) === "true";
        state.contrast = readValue(keys.contrast) === "true";
        const size = readValue(keys.size);
        state.size = sizes.includes(size) ? size : "normal";
    }

    function persistSettings() {
        if (!state.remember) {
            eraseSavedSettings();
            return;
        }
        writeValue(keys.remember, "true");
        writeValue(keys.zoom, String(state.zoom));
        writeValue(keys.size, state.size);
        writeValue(keys.bold, String(state.bold));
        writeValue(keys.warm, String(state.warm));
        writeValue(keys.contrast, String(state.contrast));
    }

    function initializeMenu() {
        const menu = document.querySelector(".site-menu");
        if (!menu) return;
        if (typeof window.matchMedia !== "function") {
            menu.open = true;
            return;
        }
        const media = window.matchMedia("(max-width: 760px)");
        const update = () => { menu.open = !media.matches; };
        update();
        media.addEventListener("change", update);
    }

    function applyZoom() {
        const button = document.querySelector("#text-size-toggle");
        if (state.zoom) root.dataset.textSize = "large";
        else delete root.dataset.textSize;
        if (!button) return;
        button.setAttribute("aria-pressed", String(state.zoom));
        const label = state.zoom ? button.dataset.enabledLabel : button.dataset.disabledLabel;
        if (label) {
            button.setAttribute("aria-label", label);
            button.title = label;
        }
    }

    function applyReadingAttributes() {
        if (state.size === "normal") delete root.dataset.readingSize;
        else root.dataset.readingSize = state.size;
        if (state.bold) root.dataset.readingBold = "enabled";
        else delete root.dataset.readingBold;
        if (state.warm) root.dataset.readingWarm = "enabled";
        else delete root.dataset.readingWarm;
    }

    function updateSizeButton() {
        const button = document.querySelector("#reading-size-cycle");
        if (!button) return;
        const next = sizes[(sizes.indexOf(state.size) + 1) % sizes.length];
        button.setAttribute("aria-label", `Taille : ${labels[state.size]}. Passer à ${labels[next]}`);
        button.title = `Taille : ${labels[state.size]} (suivant : ${labels[next]})`;
    }

    function updateBoldButton() {
        const button = document.querySelector("#reading-bold-toggle");
        if (!button) return;
        button.setAttribute("aria-pressed", String(state.bold));
        button.setAttribute("aria-label", state.bold ? "Désactiver le gras" : "Activer le gras");
        button.title = state.bold ? "Gras activé" : "Texte normal";
    }

    function updateWarmButton() {
        const button = document.querySelector("#reading-warm-toggle");
        if (!button) return;
        button.setAttribute("aria-pressed", String(state.warm));
        button.setAttribute("aria-label", state.warm ? "Désactiver la teinte chaude" : "Activer la teinte chaude");
        button.title = state.warm ? "Teinte activée" : "Teinte désactivée";
    }

    function updateContrastButton() {
        const button = document.querySelector("#reading-contrast-toggle");
        if (state.contrast) root.dataset.contrast = "high";
        else delete root.dataset.contrast;
        if (!button) return;
        button.setAttribute("aria-pressed", String(state.contrast));
        button.setAttribute("aria-label", state.contrast ? "Désactiver le contraste élevé" : "Activer le contraste élevé");
        button.title = state.contrast ? "Contraste élevé activé" : "Contraste élevé désactivé";
    }

    function applyAll() {
        applyZoom();
        applyReadingAttributes();
        updateSizeButton();
        updateBoldButton();
        updateWarmButton();
        updateContrastButton();
        const checkbox = document.querySelector("#reading-save-preferences");
        if (checkbox) checkbox.checked = state.remember;
    }

    function setReadingOpen(open, focusTrigger = false) {
        const panel = document.querySelector("#reading-settings-panel");
        const trigger = document.querySelector("#reading-toggle");
        if (!panel || !trigger) return;
        panel.hidden = !open;
        trigger.setAttribute("aria-expanded", String(open));
        trigger.setAttribute("aria-label", open ? "Fermer le confort de lecture" : "Ouvrir le confort de lecture");
        trigger.title = open ? "Fermer les réglages" : "Confort de lecture";
        trigger.closest(".es-header")?.classList.toggle("reading-open", open);
        if (focusTrigger) trigger.focus();
    }

    function hideConfirmation() {
        confirmationTimer = null;
        const output = document.querySelector("#reading-settings-confirmation");
        if (output) output.hidden = true;
    }

    function showConfirmation(text) {
        const output = document.querySelector("#reading-settings-confirmation");
        const message = document.querySelector("#reading-settings-message");
        if (confirmationTimer !== null) window.clearTimeout(confirmationTimer);
        if (message) message.textContent = text;
        if (output) output.hidden = false;
        confirmationTimer = window.setTimeout(hideConfirmation, 2000);
    }

    function applyChange(message) {
        applyAll();
        persistSettings();
        showConfirmation(message);
    }

    function resetSettings() {
        state.zoom = false;
        state.size = "normal";
        state.bold = false;
        state.warm = false;
        state.contrast = false;
        state.remember = false;
        eraseSavedSettings();
        applyAll();
        showConfirmation("Affichage par défaut rétabli");
    }

    function initializeControls() {
        document.querySelector("#text-size-toggle")?.addEventListener("click", () => {
            state.zoom = !state.zoom;
            applyChange(state.zoom ? "Zoom A+ activé" : "Zoom A+ désactivé");
        });
        document.querySelector("#reading-toggle")?.addEventListener("click", () => {
            const panel = document.querySelector("#reading-settings-panel");
            if (panel) setReadingOpen(panel.hidden);
        });
        document.querySelector("#reading-size-cycle")?.addEventListener("click", () => {
            state.size = sizes[(sizes.indexOf(state.size) + 1) % sizes.length];
            applyChange(`Taille ${labels[state.size].toLowerCase()} activée`);
        });
        document.querySelector("#reading-bold-toggle")?.addEventListener("click", () => {
            state.bold = !state.bold;
            applyChange(state.bold ? "Texte en gras activé" : "Gras désactivé");
        });
        document.querySelector("#reading-warm-toggle")?.addEventListener("click", () => {
            state.warm = !state.warm;
            applyChange(state.warm ? "Teinte chaude activée" : "Teinte chaude désactivée");
        });
        document.querySelector("#reading-contrast-toggle")?.addEventListener("click", () => {
            state.contrast = !state.contrast;
            applyChange(state.contrast ? "Contraste élevé activé" : "Contraste élevé désactivé");
        });
        document.querySelector("#reading-save-preferences")?.addEventListener("change", event => {
            state.remember = event.currentTarget.checked;
            persistSettings();
            showConfirmation(state.remember ? "Préférences enregistrées" : "Enregistrement désactivé");
        });
        document.querySelector("#reading-reset-settings")?.addEventListener("click", resetSettings);
    }

    function initializeKeyboard() {
        document.addEventListener("keydown", event => {
            if (event.key === "Escape") {
                const panel = document.querySelector("#reading-settings-panel");
                if (panel && !panel.hidden) setReadingOpen(false, true);
            }
        });
    }

    function initialize() {
        root.classList.add("js-enabled");
        delete root.dataset.reading;
        // Le contraste est restauré uniquement si la sauvegarde a été autorisée.
        eraseValue("esportify-reading-enabled");
        eraseValue("esportify-high-contrast");
        loadSettings();
        initializeMenu();
        applyAll();
        setReadingOpen(false);
        initializeControls();
        initializeKeyboard();
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initialize, { once: true });
    } else {
        initialize();
    }
})();