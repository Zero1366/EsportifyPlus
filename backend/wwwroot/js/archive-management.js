/**
 * @file Gère la visibilité et la suppression des archives depuis l’interface ; les autorisations sont contrôlées côté serveur.
 * ESPORTIFY-DOC-FICHIER
 */
// Gestion de la visibilité et de la suppression définitive des archives.
// Les autorisations et les limites de fréquence sont toujours vérifiées côté serveur.
(() => {
    "use strict";

    const visibilitySelector = "[data-archive-visibility]";
    const deleteSelector = "[data-archive-delete]";

    /**
     * Fonction findToken. Appels directs relevés : button.closest, form?.querySelector, card?.querySelector, document.querySelector. Branches if : 0. Retours explicites : 1.
     * @param {*} button Paramètre déclaré (type non inféré).
     */
    function findToken(button) {
        const form = button.closest("form");
        const card = button.closest("[data-archive-card], [data-home-management-card]");
        const input = form?.querySelector('input[name="__RequestVerificationToken"]')
            ?? card?.querySelector('input[name="__RequestVerificationToken"]')
            ?? document.querySelector('input[name="__RequestVerificationToken"]');
        return input?.value ?? "";
    }

    /**
     * Fonction statusElement. Appels directs relevés : button.closest, document.querySelector. Branches if : 1. Retours explicites : 2.
     * @param {*} button Paramètre déclaré (type non inféré).
     */
    function statusElement(button) {
        if (button.closest("[data-archive-management]")) {
            return document.querySelector("[data-archive-management-status]");
        }
        return document.querySelector("[data-home-management-status]");
    }

    /**
     * Fonction showStatus. Appels directs relevés : statusElement, output.setAttribute. Branches if : 1. Retours explicites : 0.
     * @param {*} button Paramètre déclaré (type non inféré).
     * @param {*} message Paramètre déclaré (type non inféré).
     * @param {*} isError Paramètre déclaré (type non inféré).
     */
    function showStatus(button, message, isError = false) {
        const output = statusElement(button);
        if (output) {
            output.textContent = message;
            output.setAttribute("role", isError ? "alert" : "status");
        }
    }

    /**
     * Fonction fallbackErrorMessage. Appels directs relevés : aucun appel direct relevé. Branches if : 0. Retours explicites : 4.
     * @param {*} status Paramètre déclaré (type non inféré).
     */
    function fallbackErrorMessage(status) {
        switch (status) {
            case 403:
                return "Accès refusé.";
            case 404:
                return "Élément introuvable.";
            case 429:
                return "Limite de suppressions atteinte.";
            default:
                return `Opération refusée (HTTP ${status}).`;
        }
    }

    /**
     * Fonction asynchrone readApiError. Appels directs relevés : response.json().catch, response.json, response.headers.get, fallbackErrorMessage, String(message).includes, String. Branches if : 2. Retours explicites : 1.
     * @param {*} response Paramètre déclaré (type non inféré).
     */
    async function readApiError(response) {
        const payload = await response.json().catch(() => null);
        const retryAfter = response.headers.get("Retry-After");
        let message = payload?.message ?? payload?.Message;

        if (!message) {
            message = fallbackErrorMessage(response.status);
        }
        if (response.status === 429 && retryAfter && !String(message).includes("seconde")) {
            message += ` Réessayez dans ${retryAfter} seconde(s).`;
        }
        return new Error(message);
    }

    /**
     * Fonction asynchrone apiRequest. Appels directs relevés : endpoint?.startsWith, findToken, JSON.stringify, fetch, readApiError, response.json().catch, response.json. Branches if : 6. Retours explicites : 2.
     * @param {*} button Paramètre déclaré (type non inféré).
     * @param {*} method Paramètre déclaré (type non inféré).
     * @param {*} body Paramètre déclaré (type non inféré).
     */
    async function apiRequest(button, method, body) {
        const endpoint = button.dataset.endpoint;
        if (!endpoint?.startsWith("/api/")) {
            throw new Error("Adresse de l'action invalide.");
        }

        const token = findToken(button);
        if (!token) {
            throw new Error("Jeton de sécurité introuvable. Rechargez la page.");
        }

        const headers = { "X-CSRF-TOKEN": token, "Accept": "application/json" };
        if (body !== undefined) {
            headers["Content-Type"] = "application/json";
        }

        const options = {
            method,
            credentials: "same-origin",
            headers
        };
        if (body !== undefined) {
            options.body = JSON.stringify(body);
        }

        const response = await fetch(endpoint, options);
        if (!response.ok) {
            throw await readApiError(response);
        }
        if (response.status === 204) {
            return null;
        }
        return response.json().catch(() => null);
    }

    /**
     * Fonction resolveVisibility. Appels directs relevés : aucun appel direct relevé. Branches if : 2. Retours explicites : 3.
     * @param {*} result Paramètre déclaré (type non inféré).
     * @param {*} currentlyVisible Paramètre déclaré (type non inféré).
     */
    function resolveVisibility(result, currentlyVisible) {
        if (typeof result?.isVisible === "boolean") {
            return result.isVisible;
        }
        if (typeof result?.IsVisible === "boolean") {
            return result.IsVisible;
        }
        return !currentlyVisible;
    }

    /**
     * Fonction updateVisibilityButtons. Appels directs relevés : document.querySelectorAll(visibilitySelector).forEach, document.querySelectorAll. Branches if : 0. Retours explicites : 0.
     * @param {*} endpoint Paramètre déclaré (type non inféré).
     * @param {*} visible Paramètre déclaré (type non inféré).
     */
    function updateVisibilityButtons(endpoint, visible) {
        document.querySelectorAll(visibilitySelector).forEach((other) => {
            if (other.dataset.endpoint !== endpoint) {
                return;
            }
            other.dataset.visible = String(visible);
            other.textContent = visible ? "Masquer" : "Afficher";

            const card = other.closest("[data-archive-card]");
            const description = card?.querySelector(".text-body-secondary");
            if (description) {
                description.textContent = visible
                    ? "Visible publiquement"
                    : "Masqué au public";
            }
        });
    }

    /**
     * Fonction asynchrone changeVisibility. Appels directs relevés : apiRequest, resolveVisibility, updateVisibilityButtons, showStatus. Branches if : 0. Retours explicites : 0.
     * @param {*} button Paramètre déclaré (type non inféré).
     */
    async function changeVisibility(button) {
        const currentlyVisible = button.dataset.visible === "true";
        const result = await apiRequest(button, "PUT", { isVisible: !currentlyVisible });
        const visible = resolveVisibility(result, currentlyVisible);
        updateVisibilityButtons(button.dataset.endpoint, visible);
        showStatus(button, visible ? "Élément rendu visible." : "Élément masqué.");
    }

    /**
     * Fonction confirmDeletion. Appels directs relevés : window.confirm. Branches if : 0. Retours explicites : 1.
     * @param {*} button Paramètre déclaré (type non inféré).
     */
    function confirmDeletion(button) {
        const itemName = button.dataset.name || "cet élément";
        return window.confirm(
            `Supprimer définitivement « ${itemName} » ?\n\n` +
            "Cette opération est irréversible et peut supprimer des données associées."
        );
    }

    /**
     * Fonction asynchrone deleteArchive. Appels directs relevés : apiRequest, showStatus, window.location.reload. Branches if : 0. Retours explicites : 0.
     * @param {*} button Paramètre déclaré (type non inféré).
     */
    async function deleteArchive(button) {
        await apiRequest(button, "DELETE");
        showStatus(button, "Archive supprimée. Actualisation de l'accueil…");
        window.location.reload();
    }

    /**
     * Fonction asynchrone handleAction. Appels directs relevés : button.matches, confirmDeletion, changeVisibility, deleteArchive, showStatus. Branches if : 2. Retours explicites : 1.
     * @param {*} button Paramètre déclaré (type non inféré).
     */
    async function handleAction(button) {
        const isVisibility = button.matches(visibilitySelector);
        if (!isVisibility && !confirmDeletion(button)) {
            return;
        }

        button.disabled = true;
        try {
            if (isVisibility) {
                await changeVisibility(button);
            } else {
                await deleteArchive(button);
            }
        } catch (error) {
            const message = error instanceof Error ? error.message : "Action impossible.";
            showStatus(button, message, true);
        } finally {
            button.disabled = false;
        }
    }

    document.addEventListener("click", (event) => {
        const target = event.target;
        if (!(target instanceof Element)) {
            return;
        }
        const button = target.closest(`${visibilitySelector}, ${deleteSelector}`);
        if (!(button instanceof HTMLButtonElement) || button.disabled) {
            return;
        }
        void handleAction(button);
    });
})();