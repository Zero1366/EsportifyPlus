/**
 * @file Gère les actions de gestion des tournois depuis l’accueil.
 * ESPORTIFY-DOC-FICHIER
 */

"use strict";

// =====================================
// ESPORTIFY+
// GESTION DES TOURNOIS SUR L'ACCUEIL
// =====================================

(() => {
    const panel = document.querySelector(
        "[data-home-tournament-management]"
    );

    if (!panel) {
        return;
    }

    const cards = Array.from(
        panel.querySelectorAll("[data-home-management-card]")
    );

    const globalStatus = panel.querySelector(
        "[data-home-management-status]"
    );

    const statusKey = "esportify-home-management-feedback";
    const apiPrefix = "/api/tournaments/";

    // =====================================
    // 1. MESSAGES
    // =====================================

    /**
     * Fonction showMessage. Appels directs relevés : globalStatus.classList.toggle. Branches if : 1. Retours explicites : 1.
     * @param {*} message Paramètre déclaré (type non inféré).
     * @param {*} isError Paramètre déclaré (type non inféré).
     */
    function showMessage(message, isError = false) {
        if (!globalStatus) {
            return;
        }

        globalStatus.textContent = message;

        globalStatus.classList.toggle(
            "text-danger",
            isError
        );

        globalStatus.classList.toggle(
            "text-success",
            !isError && message !== ""
        );

        globalStatus.classList.toggle(
            "text-warning",
            !isError && message === ""
        );
    }

    /**
     * Fonction rememberSuccess. Appels directs relevés : sessionStorage.setItem. Branches if : 0. Retours explicites : 0.
     * @param {*} message Paramètre déclaré (type non inféré).
     */
    function rememberSuccess(message) {
        try {
            sessionStorage.setItem(statusKey, message);
        } catch {
            // Le stockage est facultatif.
        }
    }

    /**
     * Fonction restoreSuccess. Appels directs relevés : sessionStorage.getItem, sessionStorage.removeItem, showMessage. Branches if : 1. Retours explicites : 1.
     */
    function restoreSuccess() {
        try {
            const message = sessionStorage.getItem(
                statusKey
            );

            if (!message) {
                return;
            }

            sessionStorage.removeItem(statusKey);
            showMessage(message);
        } catch {
            // Le stockage est facultatif.
        }
    }

    /**
     * Fonction errorText. Appels directs relevés : aucun appel direct relevé. Branches if : 0. Retours explicites : 1.
     * @param {*} error Paramètre déclaré (type non inféré).
     */
    function errorText(error) {
        return error instanceof Error
            ? error.message
            : "Une erreur est survenue.";
    }

    // =====================================
    // 2. LECTURE ET VALIDATION
    // =====================================

    /**
     * Fonction findField. Appels directs relevés : form.querySelector. Branches if : 1. Retours explicites : 1.
     * @param {*} form Paramètre déclaré (type non inféré).
     * @param {*} name Paramètre déclaré (type non inféré).
     */
    function findField(form, name) {
        const field = form.querySelector(
            '[name="' + name + '"]'
        );

        if (!field || typeof field.value !== "string") {
            throw new Error(
                "Champ introuvable : " + name + "."
            );
        }

        return field;
    }

    /**
     * Fonction fieldText. Appels directs relevés : findField(form, name).value.trim, findField. Branches if : 1. Retours explicites : 1.
     * @param {*} form Paramètre déclaré (type non inféré).
     * @param {*} name Paramètre déclaré (type non inféré).
     * @param {*} minimum Paramètre déclaré (type non inféré).
     * @param {*} maximum Paramètre déclaré (type non inféré).
     */
    function fieldText(form, name, minimum, maximum) {
        const value = findField(form, name).value.trim();

        if (
            value.length < minimum ||
            value.length > maximum
        ) {
            throw new Error(
                "Le champ " + name +
                " doit contenir entre " +
                minimum + " et " +
                maximum + " caractères."
            );
        }

        return value;
    }

    /**
     * Fonction readPayload. Appels directs relevés : fieldText, findField( form, "MaxPlayers" ).value.trim, findField, Number, Number.isSafeInteger, Number.isNaN, newStart.getTime, Date.now, newStart.toISOString. Branches if : 3. Retours explicites : 1.
     * @param {*} form Paramètre déclaré (type non inféré).
     * @param {*} card Paramètre déclaré (type non inféré).
     */
    function readPayload(form, card) {
        const name = fieldText(
            form,
            "Name",
            3,
            100
        );

        const description = fieldText(
            form,
            "Description",
            10,
            1000
        );

        const rawPlayers = findField(
            form,
            "MaxPlayers"
        ).value.trim();

        const maxPlayers = Number(rawPlayers);

        if (
            !rawPlayers ||
            !Number.isSafeInteger(maxPlayers) ||
            maxPlayers < 2 ||
            maxPlayers > 128
        ) {
            throw new Error(
                "La capacité doit être un entier entre 2 et 128."
            );
        }

        const rawDate = findField(
            form,
            "StartDate"
        ).value;

        const newStart = new Date(rawDate);

        if (
            !rawDate ||
            Number.isNaN(newStart.getTime())
        ) {
            throw new Error(
                "La date de lancement est invalide."
            );
        }

        // Tournoi classique : 3 minutes.
        // Tournoi rapide : 1 minute.
        const minimumMinutes =
            card.dataset.isQuick === "true" ? 1 : 3;

        if (
            newStart.getTime() <=
            Date.now() + minimumMinutes * 60000
        ) {
            throw new Error(
                "La nouvelle date doit être prévue dans plus de " +
                minimumMinutes + " minute(s)."
            );
        }

        // Le contrôleur traite StartDate comme la date
        // de lancement dans le cas d'un tournoi rapide.
        // Il recalcule alors la fin de simulation à +15 min.
        return {
            Name: name,
            Description: description,
            StartDate: newStart.toISOString(),
            MaxPlayers: maxPlayers
        };
    }

    // =====================================
    // 3. SÉCURITÉ DES REQUÊTES
    // =====================================

    /**
     * Fonction csrfToken. Appels directs relevés : form.querySelector. Branches if : 1. Retours explicites : 1.
     * @param {*} form Paramètre déclaré (type non inféré).
     */
    function csrfToken(form) {
        const field = form.querySelector(
            '[name="__RequestVerificationToken"]'
        );

        const value =
            field && typeof field.value === "string"
                ? field.value
                : "";

        if (!value) {
            throw new Error(
                "Jeton CSRF manquant. Rechargez la page."
            );
        }

        return value;
    }

    // Fonction corrigée : aucune expression régulière.
    /**
     * Fonction endpointFor. Appels directs relevés : Number, Number.isSafeInteger, String. Branches if : 1. Retours explicites : 1.
     * @param {*} card Paramètre déclaré (type non inféré).
     */
    function endpointFor(card) {
        const rawId = card.dataset.tournamentId;
        const id = Number(rawId);

        if (
            !rawId ||
            !Number.isSafeInteger(id) ||
            id <= 0 ||
            String(id) !== rawId
        ) {
            throw new Error(
                "Identifiant du tournoi invalide."
            );
        }

        return apiPrefix + id;
    }

    /**
     * Fonction asynchrone send. Appels directs relevés : endpoint.startsWith, JSON.stringify, fetch, response.json().catch, response.json. Branches if : 5. Retours explicites : 1.
     * @param {*} endpoint Paramètre déclaré (type non inféré).
     * @param {*} method Paramètre déclaré (type non inféré).
     * @param {*} token Paramètre déclaré (type non inféré).
     * @param {*} payload Paramètre déclaré (type non inféré).
     */
    async function send(endpoint, method, token, payload) {
        if (method !== "PUT" && method !== "DELETE") {
            throw new Error(
                "Méthode HTTP non autorisée."
            );
        }

        if (
            typeof endpoint !== "string" ||
            !endpoint.startsWith(apiPrefix)
        ) {
            throw new Error(
                "Adresse API non autorisée."
            );
        }

        const headers = {
            "Accept": "application/json",
            "X-CSRF-TOKEN": token
        };

        const options = {
            method: method,
            credentials: "same-origin",
            headers: headers
        };

        if (payload !== undefined) {
            headers["Content-Type"] = "application/json";
            options.body = JSON.stringify(payload);
        }

        const response = await fetch(endpoint, options);

        let data = null;

        if (response.status !== 204) {
            data = await response.json().catch(() => null);
        }

        if (!response.ok) {
            const message =
                data &&
                (
                    data.message ||
                    data.Message ||
                    data.title ||
                    data.Title
                );

            throw new Error(
                message ||
                "Opération refusée (HTTP " +
                response.status + ")."
            );
        }

        return data;
    }

    // =====================================
    // 4. CHRONOMÈTRE ET VERROUILLAGE
    // =====================================

    /**
     * Fonction lockTimestamp. Appels directs relevés : Date.parse, Number.isFinite. Branches if : 0. Retours explicites : 1.
     * @param {*} card Paramètre déclaré (type non inféré).
     */
    function lockTimestamp(card) {
        const value = Date.parse(
            card.dataset.lockAt || ""
        );

        return Number.isFinite(value)
            ? value
            : null;
    }

    /**
     * Fonction isLocked. Appels directs relevés : lockTimestamp, Date.now. Branches if : 0. Retours explicites : 1.
     * @param {*} card Paramètre déclaré (type non inféré).
     */
    function isLocked(card) {
        const lock = lockTimestamp(card);

        return lock === null || Date.now() >= lock;
    }

    /**
     * Fonction duration. Appels directs relevés : Math.max, Math.ceil, Math.floor, [hours, minutes, remainder] .map(number => String(number).padStart(2, "0") ) .join, [hours, minutes, remainder] .map. Branches if : 0. Retours explicites : 1.
     * @param {*} milliseconds Paramètre déclaré (type non inféré).
     */
    function duration(milliseconds) {
        const seconds = Math.max(
            0,
            Math.ceil(milliseconds / 1000)
        );

        const hours = Math.floor(seconds / 3600);

        const minutes = Math.floor(
            (seconds % 3600) / 60
        );

        const remainder = seconds % 60;

        return [hours, minutes, remainder]
            .map(number =>
                String(number).padStart(2, "0")
            )
            .join(":");
    }

    /**
     * Fonction closeForm. Appels directs relevés : card.querySelector, toggle.setAttribute. Branches if : 2. Retours explicites : 0.
     * @param {*} card Paramètre déclaré (type non inféré).
     */
    function closeForm(card) {
        const form = card.querySelector(
            "[data-home-tournament-edit]"
        );

        const toggle = card.querySelector(
            "[data-home-edit-toggle]"
        );

        if (form) {
            form.hidden = true;
        }

        if (toggle) {
            toggle.setAttribute(
                "aria-expanded",
                "false"
            );
        }
    }

    /**
     * Fonction renderCard. Appels directs relevés : lockTimestamp, isLocked, card.querySelector, duration, Date.now, state.classList.toggle, closeForm. Branches if : 6. Retours explicites : 0.
     * @param {*} card Paramètre déclaré (type non inféré).
     */
    function renderCard(card) {
        const lock = lockTimestamp(card);
        const locked = isLocked(card);
        const busy = card.dataset.busy === "true";

        const counter = card.querySelector(
            "[data-management-countdown]"
        );

        const state = card.querySelector(
            "[data-management-state]"
        );

        const toggle = card.querySelector(
            "[data-home-edit-toggle]"
        );

        const remove = card.querySelector(
            "[data-home-tournament-delete]"
        );

        const save = card.querySelector(
            "[data-home-save]"
        );

        if (counter) {
            counter.textContent = locked
                ? "00:00:00"
                : duration(lock - Date.now());
        }

        if (state) {
            state.textContent = locked
                ? "Verrouillé"
                : "Modifiable";

            state.classList.toggle(
                "text-danger",
                locked
            );
        }

        if (toggle) {
            toggle.disabled = locked || busy;
        }

        if (remove) {
            remove.disabled = locked || busy;
        }

        if (save) {
            save.disabled = locked || busy;
        }

        if (locked) {
            closeForm(card);
        }
    }

    /**
     * Fonction refreshTimers. Appels directs relevés : cards.forEach. Branches if : 0. Retours explicites : 0.
     */
    function refreshTimers() {
        cards.forEach(renderCard);
    }

    // =====================================
    // 5. MODIFICATION DES TOURNOIS
    // =====================================

    /**
     * Fonction initializeCard. Appels directs relevés : card.querySelector, toggle.addEventListener, cancel.addEventListener, form.addEventListener, remove.addEventListener. Branches if : 4. Retours explicites : 0.
     * @param {*} card Paramètre déclaré (type non inféré).
     */
    function initializeCard(card) {
        const toggle = card.querySelector(
            "[data-home-edit-toggle]"
        );

        const form = card.querySelector(
            "[data-home-tournament-edit]"
        );

        const cancel = card.querySelector(
            "[data-home-edit-cancel]"
        );

        const remove = card.querySelector(
            "[data-home-tournament-delete]"
        );

        const deleteTokenForm = card.querySelector(
            "[data-home-delete-token]"
        );

        // Ouvrir ou fermer le formulaire.
        if (toggle && form) {
            toggle.addEventListener("click", () => {
                if (
                    isLocked(card) ||
                    card.dataset.busy === "true"
                ) {
                    return;
                }

                form.hidden = !form.hidden;

                toggle.setAttribute(
                    "aria-expanded",
                    String(!form.hidden)
                );

                if (!form.hidden) {
                    findField(form, "Name").focus();
                }
            });
        }

        // Annuler la modification.
        if (cancel && form) {
            cancel.addEventListener("click", () => {
                if (card.dataset.busy === "true") {
                    return;
                }

                form.reset();
                closeForm(card);
            });
        }

        // Enregistrer la modification.
        if (form) {
            form.addEventListener("submit", async event => {
                event.preventDefault();

                if (
                    isLocked(card) ||
                    card.dataset.busy === "true"
                ) {
                    renderCard(card);
                    return;
                }

                if (!form.reportValidity()) {
                    return;
                }

                let payload;
                let token;

                try {
                    payload = readPayload(form, card);
                    token = csrfToken(form);
                } catch (error) {
                    showMessage(errorText(error), true);
                    return;
                }

                card.dataset.busy = "true";
                renderCard(card);

                showMessage("Modification en cours...");

                try {
                    const result = await send(
                        endpointFor(card),
                        "PUT",
                        token,
                        payload
                    );

                    const message =
                        (
                            result &&
                            (result.message || result.Message)
                        ) ||
                        "Tournoi modifié.";

                    rememberSuccess(message);
                    window.location.reload();
                } catch (error) {
                    showMessage(errorText(error), true);
                } finally {
                    card.dataset.busy = "false";
                    renderCard(card);
                }
            });
        }

        // =====================================
        // 6. SUPPRESSION DES TOURNOIS
        // =====================================

        if (remove && deleteTokenForm) {
            remove.addEventListener("click", async () => {
                if (
                    isLocked(card) ||
                    card.dataset.busy === "true"
                ) {
                    return;
                }

                const title = card.querySelector("h3");

                const name = title
                    ? title.textContent.trim()
                    : "ce tournoi";

                const confirmed = window.confirm(
                    "Supprimer définitivement « " +
                    name + " » ?"
                );

                if (!confirmed) {
                    return;
                }

                // Vérifier à nouveau après la confirmation.
                if (isLocked(card)) {
                    renderCard(card);

                    showMessage(
                        "Le délai de suppression a expiré.",
                        true
                    );

                    return;
                }

                let token;

                try {
                    token = csrfToken(deleteTokenForm);
                } catch (error) {
                    showMessage(errorText(error), true);
                    return;
                }

                card.dataset.busy = "true";
                renderCard(card);

                showMessage("Suppression en cours...");

                try {
                    await send(
                        endpointFor(card),
                        "DELETE",
                        token
                    );

                    rememberSuccess("Tournoi supprimé.");
                    window.location.reload();
                } catch (error) {
                    showMessage(errorText(error), true);
                } finally {
                    card.dataset.busy = "false";
                    renderCard(card);
                }
            });
        }
    }

    // =====================================
    // 7. INITIALISATION
    // =====================================

    restoreSuccess();

    cards.forEach(initializeCard);

    refreshTimers();

    // Actualisation locale : aucune requête HTTP.
    const timer = window.setInterval(() => {
        refreshTimers();

        if (cards.every(isLocked)) {
            window.clearInterval(timer);
        }
    }, 1000);

    document.addEventListener(
        "visibilitychange",
        () => {
            if (!document.hidden) {
                refreshTimers();
            }
        }
    );
})();
