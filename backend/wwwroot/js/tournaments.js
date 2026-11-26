/**
 * @file Gère les interactions avec les tournois et l’actualisation de leurs données.
 * ESPORTIFY-DOC-FICHIER
 */
"use strict";

// =====================================
// 1. CONFIGURATION
// =====================================

const communityTournamentStatus = document.getElementById(
    "community-tournament-status"
);

const communityTournamentStatusKey =
    "esportify-community-tournament-status";

const tournamentApiRoot = "/api/tournaments";

const tournamentCreationDelayMs = 5 * 60 * 1000;
const tournamentManagementDelayMs = 3 * 60 * 1000;
const tournamentRegistrationDelayMs = 5 * 60 * 1000;

const tournamentRefreshMs = 15000;
const tournamentRefreshBatchSize = 5;

const resultIntegerFields = {
    TeamOneScore: {
        min: 0,
        max: 2147483647,
        optional: false
    },
    TeamTwoScore: {
        min: 0,
        max: 2147483647,
        optional: false
    },
    MatchDurationMinutes: {
        min: 1,
        max: 1440,
        optional: true
    },
    RoundsPlayed: {
        min: 1,
        max: 1000,
        optional: true
    }
};

// =====================================
// 2. MESSAGES ET STOCKAGE
// =====================================

/**
 * Fonction showCommunityTournamentStatus. Appels directs relevés : aucun appel direct relevé. Branches if : 1. Retours explicites : 0.
 * @param {*} message Paramètre déclaré (type non inféré).
 */
function showCommunityTournamentStatus(message) {
    if (communityTournamentStatus) {
        communityTournamentStatus.textContent = message;
    }
}

/**
 * Fonction getTournamentError. Appels directs relevés : aucun appel direct relevé. Branches if : 0. Retours explicites : 1.
 * @param {*} error Paramètre déclaré (type non inféré).
 */
function getTournamentError(error) {
    return error instanceof Error
        ? error.message
        : "Une erreur est survenue.";
}

/**
 * Fonction saveCommunityTournamentStatus. Appels directs relevés : sessionStorage.setItem, showCommunityTournamentStatus. Branches if : 0. Retours explicites : 0.
 * @param {*} message Paramètre déclaré (type non inféré).
 */
function saveCommunityTournamentStatus(message) {
    try {
        sessionStorage.setItem(
            communityTournamentStatusKey,
            message
        );
    } catch {
        showCommunityTournamentStatus(message);
    }
}

/**
 * Fonction restoreCommunityTournamentStatus. Appels directs relevés : sessionStorage.getItem, sessionStorage.removeItem, showCommunityTournamentStatus. Branches if : 1. Retours explicites : 0.
 */
function restoreCommunityTournamentStatus() {
    try {
        const message = sessionStorage.getItem(
            communityTournamentStatusKey
        );

        if (message) {
            sessionStorage.removeItem(
                communityTournamentStatusKey
            );

            showCommunityTournamentStatus(message);
        }
    } catch {
        // Le stockage peut être indisponible.
    }
}

// =====================================
// 3. SÉCURITÉ DES REQUÊTES
// =====================================

/**
 * Fonction getTournamentToken. Appels directs relevés : form?.querySelector. Branches if : 0. Retours explicites : 1.
 * @param {*} form Paramètre déclaré (type non inféré).
 */
function getTournamentToken(form) {
    return form?.querySelector(
        "input[name='__RequestVerificationToken']"
    )?.value;
}

/**
 * Fonction getTournamentEndpoint. Appels directs relevés : endpoint.startsWith, url.pathname.startsWith. Branches if : 2. Retours explicites : 1.
 * @param {*} endpoint Paramètre déclaré (type non inféré).
 */
function getTournamentEndpoint(endpoint) {
    if (
        typeof endpoint !== "string" ||
        (
            !endpoint.startsWith(`${tournamentApiRoot}/`) &&
            endpoint !== tournamentApiRoot
        )
    ) {
        throw new Error("Adresse de tournoi invalide.");
    }

    const url = new URL(
        endpoint,
        window.location.origin
    );

    const validPath =
        url.pathname === tournamentApiRoot ||
        url.pathname.startsWith(`${tournamentApiRoot}/`);

    if (
        url.origin !== window.location.origin ||
        !validPath ||
        url.hash
    ) {
        throw new Error("Adresse API non autorisée.");
    }

    return url.pathname + url.search;
}

/**
 * Fonction asynchrone tournamentRequest. Appels directs relevés : allowedMethods.includes, JSON.stringify, fetch, getTournamentEndpoint, response.json().catch, response.json. Branches if : 5. Retours explicites : 1.
 * @param {*} endpoint Paramètre déclaré (type non inféré).
 * @param {*} method Paramètre déclaré (type non inféré).
 * @param {*} token Paramètre déclaré (type non inféré).
 * @param {*} body Paramètre déclaré (type non inféré).
 */
async function tournamentRequest(
    endpoint,
    method,
    token = null,
    body = undefined
) {
    const allowedMethods = [
        "GET",
        "POST",
        "PUT",
        "DELETE"
    ];

    if (!allowedMethods.includes(method)) {
        throw new Error("Méthode HTTP non autorisée.");
    }

    if (method !== "GET" && !token) {
        throw new Error("Jeton CSRF manquant.");
    }

    const headers = {
        Accept: "application/json"
    };

    if (method !== "GET") {
        headers["X-CSRF-TOKEN"] = token;
    }

    const options = {
        method,
        credentials: "same-origin",
        headers
    };

    if (body !== undefined) {
        headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(body);
    }

    const response = await fetch(
        getTournamentEndpoint(endpoint),
        options
    );

    const result = response.status === 204
        ? null
        : await response.json().catch(() => null);

    if (!response.ok) {
        const error = new Error(
            result?.message ??
            result?.Message ??
            result?.title ??
            result?.Title ??
            `Opération impossible (${response.status}).`
        );

        error.httpStatus = response.status;
        throw error;
    }

    return result;
}

// =====================================
// 4. VALIDATION DES DATES
// =====================================

/**
 * Fonction normalizeTournamentDate. Appels directs relevés : value.trim, Number.isNaN, date.getTime, Date.now, date.toISOString. Branches if : 3. Retours explicites : 1.
 * @param {*} value Paramètre déclaré (type non inféré).
 * @param {*} method Paramètre déclaré (type non inféré).
 */
function normalizeTournamentDate(value, method = "POST") {
    if (
        typeof value !== "string" ||
        !value.trim()
    ) {
        throw new Error(
            "La date du tournoi est obligatoire."
        );
    }

    const date = new Date(value);

    if (Number.isNaN(date.getTime())) {
        throw new TypeError(
            "La date du tournoi est invalide."
        );
    }

    const minimumDelay = method === "PUT"
        ? tournamentManagementDelayMs
        : tournamentCreationDelayMs;

    if (
        date.getTime() <=
        Date.now() + minimumDelay
    ) {
        throw new Error(
            method === "PUT"
                ? "Le tournoi doit commencer dans plus de trois minutes."
                : "Le tournoi doit commencer dans plus de cinq minutes."
        );
    }

    return date.toISOString();
}

// =====================================
// 5. VALIDATION DES ENTIERS
// =====================================

/**
 * Fonction parseTournamentInteger. Appels directs relevés : String(value).trim, String, Number, Number.isSafeInteger. Branches if : 4. Retours explicites : 2.
 * @param {*} value Paramètre déclaré (type non inféré).
 * @param {*} min Paramètre déclaré (type non inféré).
 * @param {*} max Paramètre déclaré (type non inféré).
 * @param {*} optional Paramètre déclaré (type non inféré).
 */
function parseTournamentInteger(
    value,
    min,
    max,
    optional
) {
    if (
        value != null &&
        typeof value !== "string" &&
        typeof value !== "number"
    ) {
        throw new TypeError("Valeur numérique invalide.");
    }

    const raw = value == null
        ? ""
        : String(value).trim();

    if (!raw && optional) {
        return null;
    }

    if (!raw) {
        throw new Error(
            "Un nombre obligatoire est manquant."
        );
    }

    const number = Number(raw);

    if (
        !Number.isSafeInteger(number) ||
        number < min ||
        number > max
    ) {
        throw new Error(
            `Saisissez un entier entre ${min} et ${max}.`
        );
    }

    return number;
}

// =====================================
// 6. CRÉATION ET MODIFICATION
// =====================================

// Les champs attendus sont textuels.
// FormData peut également renvoyer un File.

/**
 * Fonction getTournamentText. Appels directs relevés : value.trim. Branches if : 2. Retours explicites : 2.
 * @param {*} value Paramètre déclaré (type non inféré).
 */
function getTournamentText(value) {
    if (value == null) {
        return "";
    }

    if (typeof value !== "string") {
        throw new TypeError(
            "Un champ texte contient une valeur invalide."
        );
    }

    return value.trim();
}

/**
 * Fonction buildTournamentBody. Appels directs relevés : Object.fromEntries, new FormData(form).entries, getTournamentText, normalizeTournamentDate, parseTournamentInteger, form.querySelector. Branches if : 3. Retours explicites : 1.
 * @param {*} form Paramètre déclaré (type non inféré).
 * @param {*} method Paramètre déclaré (type non inféré).
 */
function buildTournamentBody(form, method) {
    const values = Object.fromEntries(
        new FormData(form).entries()
    );

    delete values.__RequestVerificationToken;

    values.Name = getTournamentText(values.Name);

    values.Description = getTournamentText(
        values.Description
    );

    if (
        values.Name.length < 3 ||
        values.Name.length > 100
    ) {
        throw new Error(
            "Le nom doit contenir entre 3 et 100 caractères."
        );
    }

    if (
        values.Description.length < 10 ||
        values.Description.length > 1000
    ) {
        throw new Error(
            "La description doit contenir entre 10 et 1000 caractères."
        );
    }

    values.StartDate = normalizeTournamentDate(
        values.StartDate,
        method
    );

    values.MaxPlayers = parseTournamentInteger(
        values.MaxPlayers,
        2,
        128,
        false
    );

    if (method === "POST") {
        const checkbox = form.querySelector(
            "input[name='IsSimulated']"
        );

        // Le DTO de création exige un booléen explicite.
        values.IsSimulated = checkbox?.checked === true;
    } else {
        delete values.IsSimulated;
    }

    return values;
}

/**
 * Fonction asynchrone submitTournamentMutation. Appels directs relevés : ["POST", "PUT"].includes, buildTournamentBody, tournamentRequest, getTournamentToken. Branches if : 1. Retours explicites : 1.
 * @param {*} form Paramètre déclaré (type non inféré).
 */
async function submitTournamentMutation(form) {
    const method = form.dataset.method;

    if (!["POST", "PUT"].includes(method)) {
        throw new Error("Action non autorisée.");
    }

    const body = buildTournamentBody(
        form,
        method
    );

    return tournamentRequest(
        form.dataset.endpoint,
        method,
        getTournamentToken(form),
        body
    );
}

// Mode rapide : le serveur définit la durée
// de préparation, la simulation et la capacité.

/**
 * Fonction initializeQuickTournamentForm. Appels directs relevés : document.querySelector, createForm?.querySelector, classicFields .map(name => createForm.querySelector(`[name='${name}']`) ) .filter, classicFields .map, classicInputs.map, createForm.querySelector, startInput?.closest, classicBlocks.push, [ ...new Set(classicBlocks) ].map, quickCheckbox.addEventListener, updateMode. Branches if : 3. Retours explicites : 1.
 */
function initializeQuickTournamentForm() {
    const createForm = document.querySelector(
        "form[data-tournament-mutation][data-method='POST']"
    );

    const quickCheckbox = createForm?.querySelector(
        "[data-tournament-quick-checkbox]"
    );

    if (!createForm || !quickCheckbox) {
        return;
    }

    const classicFields = [
        "Name",
        "Description",
        "StartDate",
        "MaxPlayers",
        "IsSimulated"
    ];

    const classicInputs = classicFields
        .map(name =>
            createForm.querySelector(`[name='${name}']`)
        )
        .filter(Boolean);

    const classicBlocks = [
        ...new Set(
            classicInputs.map(input =>
                input.closest("label") ?? input
            )
        )
    ];

    const startInput = createForm.querySelector(
        "[name='StartDate']"
    );

    const dateRow = startInput?.closest(".row");

    if (dateRow) {
        classicBlocks.push(dateRow);
    }

    const storedStates = classicInputs.map(input => ({
        input,
        disabled: input.disabled
    }));

    const storedBlocks = [
        ...new Set(classicBlocks)
    ].map(element => ({
        element,
        display: element.style.display
    }));

    const submitButton = createForm.querySelector(
        "button[type='submit']"
    );

    const defaultButtonText = submitButton?.textContent;

    // Le mode rapide devient disponible
    // uniquement lorsque JavaScript est prêt.
    quickCheckbox.disabled = false;

    const updateMode = () => {
        const quick = quickCheckbox.checked;

        storedStates.forEach(({ input, disabled }) => {
            input.disabled = quick || disabled;
        });

        storedBlocks.forEach(({ element, display }) => {
            element.style.display = quick
                ? "none"
                : display;
        });

        if (submitButton) {
            submitButton.textContent = quick
                ? "Créer la démonstration rapide (5 min + 15 min)"
                : defaultButtonText;
        }
    };

    quickCheckbox.addEventListener(
        "change",
        updateMode
    );

    updateMode();

    // Ancien bouton conservé dans Razor,
    // mais masqué dans l'interface.
    const immediateDemo = document.querySelector(
        "form[data-tournament-demo-immediate]"
    );

    if (immediateDemo) {
        immediateDemo.hidden = true;
        immediateDemo.style.display = "none";
    }
}

/**
 * Fonction initializeTournamentMutations. Appels directs relevés : document.querySelectorAll( "form[data-tournament-mutation]" ).forEach, document.querySelectorAll. Branches if : 0. Retours explicites : 0.
 */
function initializeTournamentMutations() {
    document.querySelectorAll(
        "form[data-tournament-mutation]"
    ).forEach(form => {
        form.addEventListener(
            "submit",
            async event => {
                event.preventDefault();

                const button = form.querySelector(
                    "button[type='submit']"
                );

                if (!button || button.disabled) {
                    return;
                }

                if (!form.reportValidity()) {
                    return;
                }

                button.disabled = true;

                showCommunityTournamentStatus(
                    "Enregistrement en cours…"
                );

                try {
                    const isQuickDemo =
                        form.dataset.method === "POST" &&
                        form.querySelector(
                            "[data-tournament-quick-checkbox]"
                        )?.checked === true;

                    const result = isQuickDemo
                        ? await tournamentRequest(
                            `${tournamentApiRoot}/demo-quick`,
                            "POST",
                            getTournamentToken(form)
                        )
                        : await submitTournamentMutation(form);

                    saveCommunityTournamentStatus(
                        result?.message ??
                        result?.Message ??
                        "Compétition enregistrée."
                    );

                    window.location.reload();
                } catch (error) {
                    showCommunityTournamentStatus(
                        getTournamentError(error)
                    );
                } finally {
                    button.disabled = false;
                }
            }
        );
    });
}

// =====================================
// 7. INSCRIPTIONS AUX TOURNOIS
// =====================================

/**
 * Fonction updateTournamentRegistrationButtons. Appels directs relevés : card.querySelector. Branches if : 2. Retours explicites : 0.
 * @param {*} card Paramètre déclaré (type non inféré).
 * @param {*} joined Paramètre déclaré (type non inféré).
 */
function updateTournamentRegistrationButtons(
    card,
    joined
) {
    const registerForm = card.querySelector(
        "form[data-api-action][data-method='POST']"
    );

    const unregisterForm = card.querySelector(
        "form[data-api-action][data-method='DELETE']"
    );

    if (registerForm) {
        registerForm.hidden = joined;
    }

    if (unregisterForm) {
        unregisterForm.hidden = !joined;
    }
}

/**
 * Fonction asynchrone refreshTournamentRegistrationCount. Appels directs relevés : tournamentRequest, Number, Number.isSafeInteger, card.querySelector, String, Math.min, Math.max. Branches if : 4. Retours explicites : 0.
 * @param {*} card Paramètre déclaré (type non inféré).
 * @param {*} endpoint Paramètre déclaré (type non inféré).
 */
async function refreshTournamentRegistrationCount(
    card,
    endpoint
) {
    const result = await tournamentRequest(
        `${endpoint}/count`,
        "GET"
    );

    const rawCount =
        result?.count ??
        result?.Count;

    const count = Number(rawCount);

    if (
        rawCount == null ||
        !Number.isSafeInteger(count) ||
        count < 0
    ) {
        throw new Error(
            "Le compteur des participants est indisponible."
        );
    }

    const countElement = card.querySelector(
        "[data-registration-count]"
    );

    const progress = card.querySelector(
        "[data-tournament-progress]"
    );

    const remaining = card.querySelector(
        "[data-tournament-remaining]"
    );

    const capacity = Number(
        card.dataset.tournamentCapacity
    );

    if (countElement) {
        countElement.textContent = String(count);
    }

    if (progress) {
        progress.value =
            Number.isSafeInteger(capacity) &&
                capacity > 0
                ? Math.min(count, capacity)
                : count;
    }

    if (
        remaining &&
        Number.isSafeInteger(capacity)
    ) {
        remaining.textContent = String(
            Math.max(0, capacity - count)
        );
    }
}

// Le verrouillage des inscriptions
// reste indépendant du délai de modification.

/**
 * Fonction getTournamentLockState. Appels directs relevés : card.querySelector, Number.isNaN, date.getTime, Date.now. Branches if : 1. Retours explicites : 2.
 * @param {*} card Paramètre déclaré (type non inféré).
 * @param {*} delayMs Paramètre déclaré (type non inféré).
 */
function getTournamentLockState(
    card,
    delayMs = tournamentRegistrationDelayMs
) {
    const dateElement = card.querySelector(
        "time[datetime]"
    );

    if (!dateElement) {
        return false;
    }

    const date = new Date(
        dateElement.dateTime
    );

    return !Number.isNaN(date.getTime()) &&
        date.getTime() <=
        Date.now() + delayMs;
}

/**
 * Fonction updateTournamentManagementLockState. Appels directs relevés : getTournamentLockState, card.querySelector, managementForm?.closest. Branches if : 2. Retours explicites : 1.
 * @param {*} card Paramètre déclaré (type non inféré).
 */
function updateTournamentManagementLockState(card) {
    if (!getTournamentLockState(card, tournamentManagementDelayMs)) {
        return;
    }

    // Seuls les formulaires de gestion classique présents sur
    // cette page sont concernés. Les inscriptions restent indépendantes.
    const managementForm = card.querySelector(
        "form[data-tournament-mutation][data-method='PUT']"
    );

    const managementSection = managementForm?.closest("details");

    if (managementSection) {
        managementSection.hidden = true;
    }
}

/**
 * Fonction updateTournamentLockState. Appels directs relevés : updateTournamentManagementLockState, getTournamentLockState, card.querySelectorAll( "form[data-api-action]" ).forEach, card.querySelectorAll. Branches if : 1. Retours explicites : 2.
 * @param {*} card Paramètre déclaré (type non inféré).
 */
function updateTournamentLockState(card) {
    updateTournamentManagementLockState(card);

    if (!getTournamentLockState(card)) {
        return false;
    }

    card.querySelectorAll(
        "form[data-api-action]"
    ).forEach(form => {
        form.hidden = true;
    });

    return true;
}

/**
 * Fonction initializeTournamentRegistrations. Appels directs relevés : document.querySelectorAll( "form[data-api-action]" ).forEach, document.querySelectorAll. Branches if : 0. Retours explicites : 0.
 */
function initializeTournamentRegistrations() {
    document.querySelectorAll(
        "form[data-api-action]"
    ).forEach(form => {
        form.addEventListener(
            "submit",
            async event => {
                event.preventDefault();

                const button = form.querySelector(
                    "button[type='submit']"
                );

                const card = form.closest(
                    "[data-tournament-card]"
                );

                const status = card?.querySelector(
                    "[data-action-status]"
                );

                if (
                    !button ||
                    !card ||
                    !status ||
                    button.disabled
                ) {
                    return;
                }

                if (updateTournamentLockState(card)) {
                    status.textContent =
                        "Les inscriptions sont clôturées.";
                    return;
                }

                button.disabled = true;

                status.textContent =
                    "Opération en cours…";

                try {
                    const result = await tournamentRequest(
                        form.dataset.endpoint,
                        form.dataset.method,
                        getTournamentToken(form)
                    );

                    status.textContent =
                        result?.message ??
                        result?.Message ??
                        "Participation mise à jour.";

                    const joined =
                        form.dataset.method === "POST";

                    updateTournamentRegistrationButtons(
                        card,
                        joined
                    );

                    try {
                        await refreshTournamentRegistrationCount(
                            card,
                            form.dataset.endpoint
                        );
                    } catch {
                        status.textContent =
                            "Action effectuée. Le compteur sera actualisé.";
                    }

                    updateTournamentLockState(card);
                } catch (error) {
                    if (error?.httpStatus === 403) {
                        status.textContent =
                            "Vous n'êtes pas autorisé à effectuer cette action. " +
                            "Vérifiez votre session et vos permissions.";
                    } else if (error?.httpStatus === 401) {
                        status.textContent =
                            "Votre session a expiré. Reconnectez-vous pour participer.";
                    } else {
                        status.textContent =
                            getTournamentError(error);
                    }
                } finally {
                    button.disabled = false;
                }
            }
        );
    });
}

// =====================================
// 8. SUPPRESSION COMMUNAUTAIRE
// =====================================

/**
 * Fonction initializeCommunityTournamentDeletion. Appels directs relevés : document.querySelectorAll( "button[data-community-tournament-delete]" ).forEach, document.querySelectorAll. Branches if : 0. Retours explicites : 0.
 */
function initializeCommunityTournamentDeletion() {
    document.querySelectorAll(
        "button[data-community-tournament-delete]"
    ).forEach(button => {
        button.addEventListener(
            "click",
            async () => {
                if (button.disabled) {
                    return;
                }

                const form = button.closest(
                    "form[data-tournament-mutation]"
                );

                if (!form) {
                    showCommunityTournamentStatus(
                        "Formulaire de sécurité introuvable."
                    );
                    return;
                }

                const card = button.closest(
                    "[data-community-tournament-card]"
                );

                const tournamentName = card
                    ?.querySelector("h3")
                    ?.textContent
                    ?.trim();

                const confirmation = tournamentName
                    ? `Supprimer définitivement le tournoi « ${tournamentName} » ?`
                    : "Supprimer définitivement ce tournoi ?";

                if (!window.confirm(confirmation)) {
                    return;
                }

                button.disabled = true;

                try {
                    const result = await tournamentRequest(
                        button.dataset.endpoint,
                        "DELETE",
                        getTournamentToken(form)
                    );

                    saveCommunityTournamentStatus(
                        result?.message ??
                        result?.Message ??
                        "Compétition supprimée."
                    );

                    window.location.reload();
                } catch (error) {
                    showCommunityTournamentStatus(
                        getTournamentError(error)
                    );
                } finally {
                    button.disabled = false;
                }
            }
        );
    });
}

// =====================================
// 9. VALIDATION DES RÉSULTATS
// =====================================

/**
 * Fonction buildTournamentResult. Appels directs relevés : Object.fromEntries, new FormData(form).entries, getTournamentText, Object.entries, parseTournamentInteger. Branches if : 2. Retours explicites : 1.
 * @param {*} form Paramètre déclaré (type non inféré).
 */
function buildTournamentResult(form) {
    const values = Object.fromEntries(
        new FormData(form).entries()
    );

    delete values.__RequestVerificationToken;

    values.TeamOneName = getTournamentText(
        values.TeamOneName
    );

    values.TeamTwoName = getTournamentText(
        values.TeamTwoName
    );

    if (
        !values.TeamOneName ||
        values.TeamOneName.length > 100 ||
        !values.TeamTwoName ||
        values.TeamTwoName.length > 100
    ) {
        throw new Error(
            "Les deux noms d'équipe sont obligatoires."
        );
    }

    for (const [field, config] of Object.entries(
        resultIntegerFields
    )) {
        values[field] = parseTournamentInteger(
            values[field],
            config.min,
            config.max,
            config.optional
        );
    }

    const mvp = getTournamentText(
        values.MvpPlayerName
    );

    if (mvp.length > 100) {
        throw new Error(
            "Le nom du MVP ne peut pas dépasser 100 caractères."
        );
    }

    values.MvpPlayerName = mvp || null;

    return values;
}

/**
 * Fonction initializeCommunityTournamentResults. Appels directs relevés : document.querySelectorAll( "form[data-community-tournament-result]" ).forEach, document.querySelectorAll. Branches if : 0. Retours explicites : 0.
 */
function initializeCommunityTournamentResults() {
    document.querySelectorAll(
        "form[data-community-tournament-result]"
    ).forEach(form => {
        form.addEventListener(
            "submit",
            async event => {
                event.preventDefault();

                const button = form.querySelector(
                    "button[type='submit']"
                );

                const status = form.querySelector(
                    "[data-community-result-status]"
                );

                if (
                    !button ||
                    !status ||
                    button.disabled
                ) {
                    return;
                }

                if (!form.reportValidity()) {
                    return;
                }

                let body;

                try {
                    body = buildTournamentResult(form);
                } catch (error) {
                    status.textContent =
                        getTournamentError(error);
                    return;
                }

                if (!window.confirm(
                    "Valider définitivement ce résultat et archiver la compétition ?"
                )) {
                    return;
                }

                button.disabled = true;

                status.textContent =
                    "Validation du résultat en cours…";

                try {
                    const result = await tournamentRequest(
                        form.dataset.endpoint,
                        "POST",
                        getTournamentToken(form),
                        body
                    );

                    saveCommunityTournamentStatus(
                        result?.message ??
                        result?.Message ??
                        "Résultat validé et tournoi archivé."
                    );

                    window.location.reload();
                } catch (error) {
                    status.textContent =
                        getTournamentError(error);
                } finally {
                    button.disabled = false;
                }
            }
        );
    });
}

// =====================================
// 10. ACTUALISATION DES SIMULATIONS
// =====================================

let tournamentRefreshPending = false;
let tournamentRefreshErrorShown = false;

/**
 * Fonction asynchrone refreshSimulatedTournamentCard. Appels directs relevés : /^\d+$/.test, tournamentRequest, encodeURIComponent, Number, Number.isSafeInteger, card.querySelector, String, Math.min, Math.max. Branches if : 7. Retours explicites : 2.
 * @param {*} card Paramètre déclaré (type non inféré).
 */
async function refreshSimulatedTournamentCard(card) {
    const tournamentId =
        card.dataset.tournamentId;

    if (
        !tournamentId ||
        !/^\d+$/.test(tournamentId)
    ) {
        throw new Error(
            "Identifiant du tournoi invalide."
        );
    }

    const tournament = await tournamentRequest(
        `${tournamentApiRoot}/${encodeURIComponent(tournamentId)}`,
        "GET"
    );

    if (
        !tournament ||
        typeof tournament !== "object"
    ) {
        throw new Error(
            "Données du tournoi indisponibles."
        );
    }

    if (tournament.isCompleted) {
        return true;
    }

    const count = Number(
        tournament.simulatedPlayersCount
    );

    const capacity = Number(
        tournament.maxPlayers
    );

    if (
        !Number.isSafeInteger(count) ||
        !Number.isSafeInteger(capacity) ||
        capacity < 2 ||
        count < 0
    ) {
        throw new Error(
            "Compteur de simulation invalide."
        );
    }

    const countElement = card.querySelector(
        "[data-simulated-count]"
    );

    const progress = card.querySelector(
        "[data-tournament-progress]"
    );

    const remaining = card.querySelector(
        "[data-tournament-remaining]"
    );

    if (countElement) {
        countElement.textContent =
            String(count);
    }

    if (progress) {
        progress.max = capacity;
        progress.value = Math.min(
            count,
            capacity
        );
    }

    if (remaining) {
        remaining.textContent = String(
            Math.max(0, capacity - count)
        );
    }

    return false;
}

/**
 * Fonction canRefreshSimulatedTournaments. Appels directs relevés : document.querySelector. Branches if : 0. Retours explicites : 1.
 */
function canRefreshSimulatedTournaments() {
    const panel = document.querySelector(
        "[data-tournament-panel='official']"
    );

    return !document.hidden && panel !== null && !panel.hidden;
}

/**
 * Fonction asynchrone refreshSimulatedTournamentBatches. Appels directs relevés : canRefreshSimulatedTournaments, cards.slice, Promise.allSettled, batch.map, results.push, refreshSimulatedTournamentBatches. Branches if : 1. Retours explicites : 2.
 * @param {*} cards Paramètre déclaré (type non inféré).
 * @param {*} index Paramètre déclaré (type non inféré).
 * @param {*} results Paramètre déclaré (type non inféré).
 */
async function refreshSimulatedTournamentBatches(cards, index = 0, results = []) {
    if (index >= cards.length || !canRefreshSimulatedTournaments()) {
        return results;
    }

    const batch = cards.slice(index, index + tournamentRefreshBatchSize);
    const batchResults = await Promise.allSettled(
        batch.map(refreshSimulatedTournamentCard)
    );

    results.push(...batchResults);

    return refreshSimulatedTournamentBatches(
        cards,
        index + tournamentRefreshBatchSize,
        results
    );
}

/**
 * Fonction asynchrone refreshSimulatedTournaments. Appels directs relevés : canRefreshSimulatedTournaments, document.querySelectorAll, refreshSimulatedTournamentBatches, results.some, window.location.reload, showCommunityTournamentStatus. Branches if : 6. Retours explicites : 4.
 */
async function refreshSimulatedTournaments() {
    if (
        tournamentRefreshPending ||
        !canRefreshSimulatedTournaments()
    ) {
        return;
    }

    const cards = [
        ...document.querySelectorAll(
            "[data-tournament-card][data-tournament-simulated='true']"
        )
    ];

    if (cards.length === 0) {
        return;
    }

    tournamentRefreshPending = true;

    try {
        const results = await refreshSimulatedTournamentBatches(cards);

        if (!canRefreshSimulatedTournaments() || results.length !== cards.length) {
            return;
        }

        const completed = results.some(
            result =>
                result.status === "fulfilled" &&
                result.value === true
        );

        if (completed) {
            window.location.reload();
            return;
        }

        const failed = results.some(
            result => result.status === "rejected"
        );

        if (
            failed &&
            !tournamentRefreshErrorShown
        ) {
            showCommunityTournamentStatus(
                "Certaines simulations n'ont pas pu être actualisées."
            );

            tournamentRefreshErrorShown = true;
        } else if (
            !failed &&
            tournamentRefreshErrorShown
        ) {
            showCommunityTournamentStatus("");
            tournamentRefreshErrorShown = false;
        }
    } finally {
        tournamentRefreshPending = false;
    }
}

// =====================================
// 11. TOURNOI IMMÉDIAT DE DÉMONSTRATION
// =====================================

/**
 * Fonction initializeImmediateTournamentDemo. Appels directs relevés : document.querySelector, form.querySelector, button.addEventListener. Branches if : 2. Retours explicites : 2.
 */
function initializeImmediateTournamentDemo() {
    const form = document.querySelector(
        "form[data-tournament-demo-immediate]"
    );

    if (!form) {
        return;
    }

    const button = form.querySelector(
        "[data-tournament-demo-button]"
    );

    const status = form.querySelector(
        "[data-tournament-demo-status]"
    );

    if (!button || !status) {
        return;
    }

    button.addEventListener(
        "click",
        async () => {
            if (button.disabled) {
                return;
            }

            if (!window.confirm(
                "Créer et archiver immédiatement un tournoi officiel fictif ? " +
                "Cette action ajoutera une archive de démonstration."
            )) {
                return;
            }

            const token = getTournamentToken(form);

            if (!token) {
                status.textContent =
                    "Jeton CSRF manquant. Rechargez la page.";
                return;
            }

            button.disabled = true;

            status.textContent =
                "Création et simulation du tournoi en cours…";

            try {
                const result = await tournamentRequest(
                    form.dataset.endpoint,
                    "POST",
                    token
                );

                try {
                    sessionStorage.setItem(
                        "esportify-tournament-category",
                        "official"
                    );
                } catch {
                    // Le rechargement fonctionne sans stockage.
                }

                saveCommunityTournamentStatus(
                    result?.message ??
                    result?.Message ??
                    "Tournoi de démonstration créé et archivé."
                );

                window.location.reload();
            } catch (error) {
                status.textContent =
                    getTournamentError(error);
            } finally {
                button.disabled = false;
            }
        }
    );
}

// =====================================
// 12. INITIALISATION GÉNÉRALE
// =====================================

restoreCommunityTournamentStatus();

initializeQuickTournamentForm();
initializeTournamentMutations();
initializeTournamentRegistrations();
initializeCommunityTournamentDeletion();
initializeCommunityTournamentResults();

// L'ancien bouton immédiat reste masqué.
// initializeImmediateTournamentDemo()
// n'est volontairement plus appelé.

document.querySelectorAll(
    "[data-tournament-card]"
).forEach(updateTournamentLockState);

window.setInterval(() => {
    document.querySelectorAll(
        "[data-tournament-card]"
    ).forEach(updateTournamentLockState);
}, 30000);

document.addEventListener(
    "visibilitychange",
    () => {
        if (!document.hidden) {
            document.querySelectorAll(
                "[data-tournament-card]"
            ).forEach(updateTournamentLockState);
            void refreshSimulatedTournaments();
        }
    }
);

if (document.querySelector(
    "[data-tournament-card][data-tournament-simulated='true']"
)) {
    window.setInterval(
        refreshSimulatedTournaments,
        tournamentRefreshMs
    );
}

// =====================================
// 13. NAVIGATION COMPACTE PAR CATÉGORIE
// =====================================

/**
 * Fonction initializeTournamentCategories. Appels directs relevés : document.querySelector, navigation.querySelectorAll, document.querySelectorAll, buttons.map, destination.querySelector, description.after, destination.append, sessionStorage.getItem, available.has, buttons.forEach, selectCategory. Branches if : 6. Retours explicites : 2.
 */
function initializeTournamentCategories() {
    const navigation = document.querySelector(
        "[data-tournament-tabs]"
    );

    if (!navigation) {
        return;
    }

    const buttons = [
        ...navigation.querySelectorAll(
            "[data-tournament-tab]"
        )
    ];

    const panels = [
        ...document.querySelectorAll(
            "[data-tournament-panel]"
        )
    ];

    const available = new Set(
        buttons.map(button =>
            button.dataset.tournamentTab
        )
    );

    if (
        buttons.length !== 3 ||
        panels.length !== 3
    ) {
        return;
    }

    // Le formulaire de création reste unique.
    // Il est déplacé dans la bonne catégorie.
    const creation = document.querySelector(
        "[data-tournament-create]"
    );

    if (creation) {
        const destination = document.querySelector(
            `[data-tournament-panel='${navigation.dataset.defaultTab}']`
        );

        if (destination) {
            const description = destination.querySelector(
                "p.text-body-secondary"
            );

            if (description) {
                description.after(creation);
            } else {
                destination.append(creation);
            }
        }
    }

    const storageKey =
        "esportify-tournament-category";

    let preferred =
        navigation.dataset.defaultTab ||
        "official";

    try {
        const stored = sessionStorage.getItem(
            storageKey
        );

        if (available.has(stored)) {
            preferred = stored;
        }
    } catch {
        // Navigation disponible même sans stockage.
    }

    const hashToTab = {
        "#official-tournaments-title": "official",
        "#community-tournaments-title": "community",
        "#friendly-matches-title": "friendly"
    };

    preferred =
        hashToTab[window.location.hash] ||
        preferred;

    /**
     * Fonction selectCategory. Appels directs relevés : available.has, button.classList.toggle, button.setAttribute, String, button.focus, window.history.replaceState, sessionStorage.setItem, refreshSimulatedTournaments. Branches if : 4. Retours explicites : 1.
     * @param {*} category Paramètre déclaré (type non inféré).
     * @param {*} moveFocus Paramètre déclaré (type non inféré).
     */
    function selectCategory(
        category,
        moveFocus = false
    ) {
        if (!available.has(category)) {
            return;
        }

        for (const button of buttons) {
            const active =
                button.dataset.tournamentTab === category;

            button.classList.toggle(
                "btn-primary",
                active
            );

            button.classList.toggle(
                "btn-outline-secondary",
                !active
            );

            button.setAttribute(
                "aria-pressed",
                String(active)
            );

            if (active && moveFocus) {
                button.focus();
            }
        }

        for (const panel of panels) {
            panel.hidden =
                panel.dataset.tournamentPanel !== category;
        }

        const categoryHash = category === "friendly"
            ? "#friendly-matches-title"
            : `#${category}-tournaments-title`;

        if (window.location.hash !== categoryHash) {
            const url = new URL(window.location.href);
            url.hash = categoryHash;
            window.history.replaceState(window.history.state, "", url);
        }

        try {
            sessionStorage.setItem(
                storageKey,
                category
            );
        } catch {
            // Le choix reste valide pendant la page.
        }

        if (category === "official") {
            void refreshSimulatedTournaments();
        }
    }

    buttons.forEach((button, index) => {
        button.addEventListener("click", () => {
            selectCategory(
                button.dataset.tournamentTab
            );
        });

        button.addEventListener(
            "keydown",
            event => {
                let targetButton;

                switch (event.key) {
                    case "ArrowRight":
                        targetButton = buttons[
                            (index + 1) % buttons.length
                        ];
                        break;

                    case "ArrowLeft":
                        targetButton = buttons[
                            (index + buttons.length - 1) %
                            buttons.length
                        ];
                        break;

                    case "Home":
                        targetButton = buttons[0];
                        break;

                    case "End":
                        targetButton = buttons.at(-1);
                        break;

                    default:
                        return;
                }

                event.preventDefault();

                selectCategory(
                    targetButton.dataset.tournamentTab,
                    true
                );
            }
        );
    });

    selectCategory(preferred);
}

initializeTournamentCategories();