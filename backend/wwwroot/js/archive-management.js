// Gestion de la visibilité et de la suppression définitive des archives.
// Les autorisations et les limites de fréquence sont toujours vérifiées côté serveur.
(() => {
    "use strict";

    const visibilitySelector = "[data-archive-visibility]";
    const deleteSelector = "[data-archive-delete]";

    function findToken(button) {
        const form = button.closest("form");
        const card = button.closest("[data-archive-card], [data-home-management-card]");
        const input = form?.querySelector('input[name="__RequestVerificationToken"]')
            ?? card?.querySelector('input[name="__RequestVerificationToken"]')
            ?? document.querySelector('input[name="__RequestVerificationToken"]');
        return input?.value ?? "";
    }

    function statusElement(button) {
        if (button.closest("[data-archive-management]")) {
            return document.querySelector("[data-archive-management-status]");
        }
        return document.querySelector("[data-home-management-status]");
    }

    function showStatus(button, message, isError = false) {
        const output = statusElement(button);
        if (output) {
            output.textContent = message;
            output.setAttribute("role", isError ? "alert" : "status");
        }
    }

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

    function resolveVisibility(result, currentlyVisible) {
        if (typeof result?.isVisible === "boolean") {
            return result.isVisible;
        }
        if (typeof result?.IsVisible === "boolean") {
            return result.IsVisible;
        }
        return !currentlyVisible;
    }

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

    async function changeVisibility(button) {
        const currentlyVisible = button.dataset.visible === "true";
        const result = await apiRequest(button, "PUT", { isVisible: !currentlyVisible });
        const visible = resolveVisibility(result, currentlyVisible);
        updateVisibilityButtons(button.dataset.endpoint, visible);
        showStatus(button, visible ? "Élément rendu visible." : "Élément masqué.");
    }

    function confirmDeletion(button) {
        const itemName = button.dataset.name || "cet élément";
        return window.confirm(
            `Supprimer définitivement « ${itemName} » ?\n\n` +
            "Cette opération est irréversible et peut supprimer des données associées."
        );
    }

    async function deleteArchive(button) {
        await apiRequest(button, "DELETE");
        showStatus(button, "Archive supprimée. Actualisation de l'accueil…");
        window.location.reload();
    }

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