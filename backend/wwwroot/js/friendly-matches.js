"use strict";

// =====================================
// 1. CONFIGURATION ET FONCTIONS COMMUNES
// =====================================

const friendlyForm = document.getElementById("friendly-match-form");
const friendlyApiRoot = "/api/friendly-matches";
const friendlyLockDelayMs = 5 * 60 * 1000;
const friendlyStatusKey = "esportify-friendly-status";
const friendlyInitialBatchSize = 2;
const friendlyPanel = document.querySelector("[data-tournament-panel='friendly']");
const friendlyInitialLoads = [];
let friendlyLoadPending = false;

function getFriendlyToken(form) {
    return form?.querySelector(
        "input[name='__RequestVerificationToken']"
    )?.value;
}

function getFriendlyError(error) {
    return error instanceof Error
        ? error.message
        : "Une erreur est survenue.";
}

function saveFriendlyStatus(message) {
    try {
        sessionStorage.setItem(friendlyStatusKey, message);
    } catch {
        // Le stockage peut être indisponible.
    }
}

function restoreFriendlyStatus() {
    const status = document.getElementById(
        "friendly-match-status"
    );

    if (!status) {
        return;
    }

    try {
        const message = sessionStorage.getItem(
            friendlyStatusKey
        );

        if (message) {
            status.textContent = message;
            sessionStorage.removeItem(friendlyStatusKey);
        }
    } catch {
        // La page reste fonctionnelle sans sessionStorage.
    }
}

// =====================================
// 2. VALIDATION DES DATES
// =====================================

function validateFriendlyDate(value) {
    if (typeof value !== "string" || !value.trim()) {
        throw new Error("La date du match est obligatoire.");
    }

    const date = new Date(value);

    if (Number.isNaN(date.getTime())) {
        throw new TypeError("La date du match est invalide.");
    }

    if (date.getTime() <= Date.now() + friendlyLockDelayMs) {
        throw new Error(
            "Le match doit commencer dans plus de cinq minutes."
        );
    }

    return date.toISOString();
}

// =====================================
// 3. PRÉPARATION DES DONNÉES
// =====================================

function getFriendlyTextField(formData, fieldName) {
    const value = formData.get(fieldName);

    if (value === null) {
        return "";
    }

    if (typeof value !== "string") {
        throw new TypeError("Un champ texte contient une valeur invalide.");
    }

    return value.trim();
}

function getFriendlyMatchData(form) {
    const formData = new FormData(form);

    const name = getFriendlyTextField(formData, "Name");
    const description = getFriendlyTextField(formData, "Description");
    const gameName = getFriendlyTextField(formData, "GameName");
    const maxPlayers = Number(getFriendlyTextField(formData, "MaxPlayers"));

    const startDate = validateFriendlyDate(
        getFriendlyTextField(formData, "StartDate")
    );

    if (name.length < 3 || name.length > 100) {
        throw new Error(
            "Le nom doit contenir entre 3 et 100 caractères."
        );
    }

    if (description.length < 10 ||
        description.length > 1000) {
        throw new Error(
            "La description doit contenir entre 10 et 1000 caractères."
        );
    }

    if (!gameName || gameName.length > 100) {
        throw new Error("Le nom du jeu est invalide.");
    }

    if (!Number.isSafeInteger(maxPlayers) ||
        maxPlayers < 2 ||
        maxPlayers > 128) {
        throw new Error(
            "Le nombre de joueurs doit être compris entre 2 et 128."
        );
    }

    return {
        name,
        description,
        gameName,
        startDate,
        maxPlayers
    };
}

// =====================================
// 4. VALIDATION DES ENDPOINTS API
// =====================================

function validateFriendlyEndpoint(endpoint) {
    if (typeof endpoint !== "string" ||
        !endpoint.startsWith(friendlyApiRoot)) {
        throw new Error("Adresse API invalide.");
    }

    const url = new URL(
        endpoint,
        window.location.origin
    );

    const validPath =
        url.pathname === friendlyApiRoot ||
        url.pathname.startsWith(`${friendlyApiRoot}/`);

    if (url.origin !== window.location.origin ||
        !validPath ||
        url.hash) {
        throw new Error("Adresse API non autorisée.");
    }

    return url.pathname + url.search;
}

// =====================================
// 5. REQUÊTES API
// =====================================

async function sendFriendlyRequest(
    endpoint,
    method,
    token = null,
    data = null
) {
    const requestMethod = method?.toUpperCase();

    const allowedMethods = [
        "GET",
        "POST",
        "PUT",
        "DELETE"
    ];

    if (!allowedMethods.includes(requestMethod)) {
        throw new Error("Méthode HTTP invalide.");
    }

    if (requestMethod !== "GET" && !token) {
        throw new Error("Jeton CSRF manquant.");
    }

    const headers = {
        Accept: "application/json"
    };

    if (requestMethod !== "GET") {
        headers["X-CSRF-TOKEN"] = token;
    }

    const options = {
        method: requestMethod,
        credentials: "same-origin",
        headers
    };

    if (data !== null) {
        headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(data);
    }

    const response = await fetch(
        validateFriendlyEndpoint(endpoint),
        options
    );

    const result = response.status === 204
        ? null
        : await response.json().catch(() => null);

    if (!response.ok) {
        throw new Error(
            result?.message ??
            result?.Message ??
            result?.title ??
            result?.Title ??
            `La requête a échoué (${response.status}).`
        );
    }

    return result;
}

// =====================================
// 6. VERROUILLAGE DES MATCHS
// =====================================

function isFriendlyMatchLocked(card) {
    return card.dataset.matchStarted === "true";
}

function hideFriendlyActions(card) {
    const joinForm = card.querySelector(
        "[data-friendly-join-form]"
    );

    const leaveForm = card.querySelector(
        "[data-friendly-leave-form]"
    );

    const editForm = card.querySelector(
        "[data-friendly-edit-form]"
    );

    const editButton = card.querySelector(
        "[data-friendly-edit-toggle]"
    );

    const deleteButton = card.querySelector(
        "[data-friendly-delete]"
    );

    if (joinForm) {
        joinForm.hidden = true;
    }

    if (leaveForm) {
        leaveForm.hidden = true;
    }

    if (editForm) {
        editForm.hidden = true;
    }

    if (editButton) {
        editButton.hidden = true;
        editButton.setAttribute("aria-expanded", "false");
    }

    if (deleteButton) {
        deleteButton.hidden = true;
    }
}

function updateFriendlyLockState(card) {
    // Le rendu Razor signale déjà le verrouillage initial.
    // Ce contrôle empêche de réafficher des actions interdites.
    if (isFriendlyMatchLocked(card)) {
        hideFriendlyActions(card);
        return true;
    }

    const dateElement = card.querySelector("time[datetime]");

    if (!dateElement) {
        return false;
    }

    const startDate = new Date(dateElement.dateTime);

    if (Number.isNaN(startDate.getTime())) {
        return false;
    }

    const locked =
        startDate.getTime() <= Date.now() + friendlyLockDelayMs;

    if (locked) {
        card.dataset.matchStarted = "true";
        hideFriendlyActions(card);
    }

    return locked;
}

// =====================================
// 7. CRÉATION D'UN MATCH AMICAL
// =====================================

function initializeFriendlyCreation() {
    if (!friendlyForm) {
        return;
    }

    const status = document.getElementById(
        "friendly-match-status"
    );

    friendlyForm.addEventListener("submit", async (event) => {
        event.preventDefault();

        const button = friendlyForm.querySelector(
            "button[type='submit']"
        );

        if (!status || !button || button.disabled) {
            return;
        }

        if (!friendlyForm.reportValidity()) {
            return;
        }

        button.disabled = true;
        status.textContent = "Création en cours…";

        try {
            const token = getFriendlyToken(friendlyForm);
            const match = getFriendlyMatchData(friendlyForm);

            await sendFriendlyRequest(
                friendlyApiRoot,
                "POST",
                token,
                match
            );

            saveFriendlyStatus(
                "Match créé. Vous êtes le premier participant."
            );

            friendlyForm.reset();
            window.location.reload();
        } catch (error) {
            status.textContent = getFriendlyError(error);
        } finally {
            button.disabled = false;
        }
    });
}

// =====================================
// 8. COMPTEUR DES PARTICIPANTS
// =====================================

async function refreshFriendlyCount(card, matchId) {
    const countElement = card.querySelector(
        "[data-friendly-registration-count]"
    );

    if (!countElement) {
        return null;
    }

    const result = await sendFriendlyRequest(
        `${friendlyApiRoot}/${matchId}/participants/count`,
        "GET"
    );

    const count = result?.count ?? result?.Count;

    if (!Number.isSafeInteger(count) || count < 0) {
        throw new Error(
            "Le nombre de participants est indisponible."
        );
    }

    countElement.textContent = String(count);

    return count;
}

// =====================================
// 9. ÉTAT DE PARTICIPATION
// =====================================

async function getFriendlyParticipation(matchId) {
    const result = await sendFriendlyRequest(
        `${friendlyApiRoot}/${matchId}/participants/mine`,
        "GET"
    );

    return result?.isRegistered === true ||
        result?.IsRegistered === true;
}

function displayFriendlyRegistration(
    card,
    isRegistered,
    count
) {
    const joinForm = card.querySelector(
        "[data-friendly-join-form]"
    );

    const leaveForm = card.querySelector(
        "[data-friendly-leave-form]"
    );

    const status = card.querySelector(
        "[data-friendly-registration-status]"
    );

    if (!joinForm || !leaveForm || !status) {
        return;
    }

    if (updateFriendlyLockState(card)) {
        status.textContent =
            "Inscriptions clôturées : début imminent ou match commencé.";
        return;
    }

    const capacity = Number(
        card.dataset.matchCapacity
    );

    const isFull =
        Number.isSafeInteger(capacity) &&
        count !== null &&
        count >= capacity;

    joinForm.hidden = isRegistered || isFull;
    leaveForm.hidden = !isRegistered;

    if (isRegistered) {
        status.textContent = "Vous participez à ce match.";
    } else if (isFull) {
        status.textContent = "Ce match est complet.";
    } else {
        status.textContent = "";
    }
}

// =====================================
// 10. INSCRIPTION ET DÉSINSCRIPTION
// =====================================

function initializeFriendlyRegistration(card, matchId) {
    const joinForm = card.querySelector(
        "[data-friendly-join-form]"
    );

    const leaveForm = card.querySelector(
        "[data-friendly-leave-form]"
    );

    const status = card.querySelector(
        "[data-friendly-registration-status]"
    );

    if (!joinForm || !leaveForm || !status) {
        return null;
    }

    let pending = false;

    async function updateRegistrationState() {
        const [count, participation] = await Promise.allSettled([
            refreshFriendlyCount(card, matchId),
            getFriendlyParticipation(matchId)
        ]);

        if (count.status === "rejected") {
            throw new Error(getFriendlyError(count.reason));
        }

        if (participation.status === "rejected") {
            throw new Error(getFriendlyError(participation.reason));
        }

        displayFriendlyRegistration(card, participation.value, count.value);
    }

    async function submitRegistration(form, method, action) {
        const button = form.querySelector(
            "button[type='submit']"
        );

        if (!button || button.disabled || pending) {
            return;
        }

        if (updateFriendlyLockState(card)) {
            status.textContent =
                "Les inscriptions sont clôturées.";
            return;
        }

        pending = true;
        button.disabled = true;

        status.textContent = method === "POST"
            ? "Inscription en cours…"
            : "Désinscription en cours…";

        try {
            const token = getFriendlyToken(form);

            await sendFriendlyRequest(
                `${friendlyApiRoot}/${matchId}/${action}`,
                method,
                token
            );

            await updateRegistrationState();
        } catch (error) {
            const initialError = getFriendlyError(error);

            try {
                await updateRegistrationState();
            } catch {
                // Conserver l'erreur initiale.
            }

            status.textContent = initialError;
        } finally {
            button.disabled = false;
            pending = false;
        }
    }

    joinForm.addEventListener("submit", async (event) => {
        event.preventDefault();

        await submitRegistration(
            joinForm,
            "POST",
            "join"
        );
    });

    leaveForm.addEventListener("submit", async (event) => {
        event.preventDefault();

        await submitRegistration(
            leaveForm,
            "DELETE",
            "leave"
        );
    });

    return async () => {
        if (updateFriendlyLockState(card)) {
            displayFriendlyRegistration(card, false, null);
            await loadFriendlyCount(card, matchId);
            return;
        }

        try {
            await updateRegistrationState();
        } catch (error) {
            markFriendlyCountUnavailable(card);
            status.textContent = getFriendlyError(error);
        }
    };
}

// =====================================
// 11. MODIFICATION ET SUPPRESSION
// =====================================

function initializeFriendlyManagement(card, matchId) {
    const editButton = card.querySelector(
        "[data-friendly-edit-toggle]"
    );

    const deleteButton = card.querySelector(
        "[data-friendly-delete]"
    );

    const cancelButton = card.querySelector(
        "[data-friendly-edit-cancel]"
    );

    const editForm = card.querySelector(
        "[data-friendly-edit-form]"
    );

    const status = card.querySelector(
        "[data-friendly-status]"
    );

    if (!editButton || !deleteButton ||
        !cancelButton || !editForm || !status) {
        return;
    }

    const endpoint = `${friendlyApiRoot}/${matchId}`;

    // AFFICHER OU MASQUER LE FORMULAIRE

    editButton.addEventListener("click", () => {
        if (updateFriendlyLockState(card)) {
            status.textContent =
                "Ce match ne peut plus être modifié.";
            return;
        }

        const isOpening = editForm.hidden;

        editForm.hidden = !isOpening;

        editButton.setAttribute(
            "aria-expanded",
            String(isOpening)
        );

        if (isOpening) {
            editForm.querySelector(
                "input[name='Name']"
            )?.focus();
        }
    });

    // ANNULER LA MODIFICATION

    cancelButton.addEventListener("click", () => {
        editForm.reset();
        editForm.hidden = true;

        editButton.setAttribute(
            "aria-expanded",
            "false"
        );

        status.textContent = "";
        editButton.focus();
    });

    // ENREGISTRER UNE MODIFICATION

    editForm.addEventListener("submit", async (event) => {
        event.preventDefault();

        const button = editForm.querySelector(
            "button[type='submit']"
        );

        if (!button || button.disabled) {
            return;
        }

        if (updateFriendlyLockState(card)) {
            status.textContent =
                "Ce match ne peut plus être modifié.";
            return;
        }

        if (!editForm.reportValidity()) {
            return;
        }

        button.disabled = true;
        status.textContent = "Modification en cours…";

        try {
            const token = getFriendlyToken(editForm);
            const match = getFriendlyMatchData(editForm);

            await sendFriendlyRequest(
                endpoint,
                "PUT",
                token,
                match
            );

            saveFriendlyStatus(
                "Match modifié avec succès."
            );

            window.location.reload();
        } catch (error) {
            status.textContent = getFriendlyError(error);
        } finally {
            button.disabled = false;
        }
    });

    // SUPPRESSION

    deleteButton.addEventListener("click", async () => {
        if (deleteButton.disabled) {
            return;
        }

        if (updateFriendlyLockState(card)) {
            status.textContent =
                "Ce match ne peut plus être supprimé.";
            return;
        }

        if (!window.confirm(
            "Voulez-vous vraiment supprimer ce match amical ?"
        )) {
            return;
        }

        deleteButton.disabled = true;
        status.textContent = "Suppression en cours…";

        try {
            const token = getFriendlyToken(editForm);

            await sendFriendlyRequest(
                endpoint,
                "DELETE",
                token
            );

            saveFriendlyStatus(
                "Match supprimé avec succès."
            );

            window.location.reload();
        } catch (error) {
            status.textContent = getFriendlyError(error);
        } finally {
            deleteButton.disabled = false;
        }
    });
}

// =====================================
// 12. INITIALISATION DES CARTES
// =====================================

function markFriendlyCountUnavailable(card) {
    const countElement = card.querySelector(
        "[data-friendly-registration-count]"
    );

    if (countElement?.textContent?.trim() === "…") {
        countElement.textContent = "Indisponible";
    }
}

async function loadFriendlyCount(card, matchId) {
    try {
        await refreshFriendlyCount(card, matchId);
    } catch {
        markFriendlyCountUnavailable(card);
    }
}

function canLoadFriendlyCards() {
    return !document.hidden && !friendlyPanel?.hidden;
}

async function loadFriendlyInitialBatches() {
    if (!canLoadFriendlyCards() || friendlyInitialLoads.length === 0) {
        return;
    }

    const batch = friendlyInitialLoads.splice(0, friendlyInitialBatchSize);
    await Promise.allSettled(batch.map(load => load()));
    return loadFriendlyInitialBatches();
}

async function loadVisibleFriendlyCards() {
    if (friendlyLoadPending || !canLoadFriendlyCards()) {
        return;
    }

    friendlyLoadPending = true;
    try {
        await loadFriendlyInitialBatches();
    } finally {
        friendlyLoadPending = false;
    }
}

function initializeFriendlyCards() {
    document.querySelectorAll(
        "[data-friendly-card]"
    ).forEach(card => {
        const matchId = Number(card.dataset.matchId);

        if (!Number.isSafeInteger(matchId) || matchId <= 0) {
            return;
        }

        updateFriendlyLockState(card);

        const loadRegistration = initializeFriendlyRegistration(card, matchId);
        friendlyInitialLoads.push(
            loadRegistration ?? (() => loadFriendlyCount(card, matchId))
        );

        initializeFriendlyManagement(card, matchId);
    });
}

function refreshFriendlyLocks() {
    if (!document.hidden) {
        document.querySelectorAll(
            "[data-friendly-card]"
        ).forEach(updateFriendlyLockState);
    }
}

function initializeFriendlyVisibility() {
    if (friendlyPanel) {
        const observer = new MutationObserver(() => {
            if (!friendlyPanel.hidden) {
                refreshFriendlyLocks();
                void loadVisibleFriendlyCards();
            }
        });

        observer.observe(friendlyPanel, {
            attributes: true,
            attributeFilter: ["hidden"]
        });
    }

    document.addEventListener("visibilitychange", () => {
        refreshFriendlyLocks();
        void loadVisibleFriendlyCards();
    });

    void loadVisibleFriendlyCards();
}

// =====================================
// 13. INITIALISATION GÉNÉRALE
// =====================================

restoreFriendlyStatus();
initializeFriendlyCreation();
initializeFriendlyCards();
initializeFriendlyVisibility();

window.setInterval(refreshFriendlyLocks, 1000);