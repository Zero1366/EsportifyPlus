/**
 * @file Gère les interactions avec les événements communautaires et leur actualisation.
 * ESPORTIFY-DOC-FICHIER
 */
"use strict";

// =====================================
// 1. CONFIGURATION
// =====================================

const eventStatus = document.getElementById("event-status");
const eventApiRoot = "/api/community-events";
const refreshIntervalMs = 30000;
const eventRefreshBatchSize = 5;
// Les inscriptions classiques ferment cinq minutes avant le début.
const registrationLockDelayMs = 5 * 60 * 1000;
// La gestion d'un événement suit les mêmes règles que les tournois.
const classicManagementLockDelayMs = 3 * 60 * 1000;
const quickManagementLockDelayMs = 1 * 60 * 1000;
const quickPreparationDurationMs = 5 * 60 * 1000;
const quickEventDurationMs = 15 * 60 * 1000;
const eventStatusKey = "esportify-event-status";

// =====================================
// 2. AFFICHAGE DES MESSAGES
// =====================================

/**
 * Fonction showStatus. Appels directs relevés : aucun appel direct relevé. Branches if : 1. Retours explicites : 0.
 * @param {*} message Paramètre déclaré (type non inféré).
 */
function showStatus(message) {
    if (eventStatus) {
        eventStatus.textContent = message;
    }
}

/**
 * Fonction errorMessage. Appels directs relevés : aucun appel direct relevé. Branches if : 0. Retours explicites : 1.
 * @param {*} error Paramètre déclaré (type non inféré).
 */
function errorMessage(error) {
    return error instanceof Error
        ? error.message
        : "Une erreur est survenue.";
}

/**
 * Fonction saveEventStatus. Appels directs relevés : sessionStorage.setItem. Branches if : 0. Retours explicites : 0.
 * @param {*} message Paramètre déclaré (type non inféré).
 */
function saveEventStatus(message) {
    try {
        sessionStorage.setItem(eventStatusKey, message);
    } catch {
        // Le stockage peut être indisponible.
    }
}

/**
 * Fonction restoreEventStatus. Appels directs relevés : sessionStorage.getItem, showStatus, sessionStorage.removeItem. Branches if : 1. Retours explicites : 0.
 */
function restoreEventStatus() {
    try {
        const message = sessionStorage.getItem(eventStatusKey);

        if (message) {
            showStatus(message);
            sessionStorage.removeItem(eventStatusKey);
        }
    } catch {
        // La page reste utilisable sans sessionStorage.
    }
}

// =====================================
// 3. SÉCURITÉ DES REQUÊTES
// =====================================

/**
 * Fonction getToken. Appels directs relevés : form?.querySelector. Branches if : 0. Retours explicites : 1.
 * @param {*} form Paramètre déclaré (type non inféré).
 */
function getToken(form) {
    return form?.querySelector(
        "input[name='__RequestVerificationToken']"
    )?.value;
}

/**
 * Fonction validateEndpoint. Appels directs relevés : endpoint.startsWith, url.pathname.startsWith. Branches if : 2. Retours explicites : 1.
 * @param {*} endpoint Paramètre déclaré (type non inféré).
 */
function validateEndpoint(endpoint) {
    if (typeof endpoint !== "string" ||
        !endpoint.startsWith(eventApiRoot) ||
        endpoint.startsWith("//")) {
        throw new Error("Adresse API invalide.");
    }

    const url = new URL(endpoint, window.location.origin);

    const validPath =
        url.pathname === eventApiRoot ||
        url.pathname.startsWith(`${eventApiRoot}/`);

    if (url.origin !== window.location.origin ||
        !validPath ||
        url.hash) {
        throw new Error("Adresse API non autorisée.");
    }

    return url.pathname + url.search;
}

/**
 * Fonction asynchrone sendEventRequest. Appels directs relevés : method?.toUpperCase, ["GET", "POST", "PUT", "DELETE"].includes, JSON.stringify, fetch, validateEndpoint, response.json().catch, response.json. Branches if : 5. Retours explicites : 1.
 * @param {*} endpoint Paramètre déclaré (type non inféré).
 * @param {*} method Paramètre déclaré (type non inféré).
 * @param {*} token Paramètre déclaré (type non inféré).
 * @param {*} body Paramètre déclaré (type non inféré).
 */
async function sendEventRequest(endpoint, method, token, body) {
    const requestMethod = method?.toUpperCase();

    if (!["GET", "POST", "PUT", "DELETE"].includes(requestMethod)) {
        throw new Error("Méthode HTTP non autorisée.");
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
        headers,
        credentials: "same-origin"
    };

    if (body !== undefined) {
        headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(body);
    }

    const response = await fetch(
        validateEndpoint(endpoint),
        options
    );

    const result = response.status === 204
        ? null
        : await response.json().catch(() => null);

    if (!response.ok) {
        const error = new Error(
            result?.message ??
            result?.Message ??
            "Action impossible. Vérifiez les données et réessayez."
        );

        // Conserver le statut HTTP pour distinguer une ressource
        // supprimée d'une panne réseau ou d'un accès refusé.
        error.httpStatus = response.status;
        throw error;
    }

    return result;
}

// =====================================
// 4. VALIDATION DES DATES
// =====================================

/**
 * Fonction normalizeDates. Appels directs relevés : Number.isNaN, date.getTime, dates.StartDate.getTime, Date.now, dates.StartDate.toISOString, dates.EndDate.toISOString. Branches if : 4. Retours explicites : 0.
 * @param {*} values Paramètre déclaré (type non inféré).
 * @param {*} isCreate Paramètre déclaré (type non inféré).
 */
function normalizeDates(values, isCreate = false) {
    const dates = {};

    for (const field of ["StartDate", "EndDate"]) {
        if (!values[field]) {
            throw new Error(
                "Les dates de l'événement sont obligatoires."
            );
        }

        const date = new Date(values[field]);

        if (Number.isNaN(date.getTime())) {
            throw new TypeError(
                "Les dates de l'événement sont invalides."
            );
        }

        dates[field] = date;
    }

    if (dates.EndDate <= dates.StartDate) {
        throw new Error(
            "La date de fin doit être postérieure à la date de début."
        );
    }

    const minimumDelay = isCreate
        ? registrationLockDelayMs
        : classicManagementLockDelayMs;

    if (dates.StartDate.getTime() <= Date.now() + minimumDelay) {
        throw new Error(isCreate
            ? "L'événement doit commencer dans plus de cinq minutes."
            : "Le début modifié doit être à plus de trois minutes.");
    }

    values.StartDate = dates.StartDate.toISOString();
    values.EndDate = dates.EndDate.toISOString();
}

// =====================================
// 5. VALIDATION DES COLLECTES FICTIVES
// =====================================

/**
 * Fonction normalizeDonationGoal. Appels directs relevés : Object.hasOwn, values.Category?.toLowerCase, Number, Number.isFinite, Math.abs, Math.round. Branches if : 4. Retours explicites : 2.
 * @param {*} values Paramètre déclaré (type non inféré).
 */
function normalizeDonationGoal(values) {
    if (!Object.hasOwn(values, "DonationGoal")) {
        return;
    }

    const isSimulated = values.IsSimulated === true;

    const isCharity =
        values.Category?.toLowerCase() === "charity";

    if (!isSimulated || !isCharity) {
        values.DonationGoal = 0;
        return;
    }

    const goal = Number(values.DonationGoal);

    if (!Number.isFinite(goal) ||
        goal <= 0 ||
        goal > 100000000) {
        throw new RangeError(
            "L'objectif fictif doit être compris entre " +
            "0,01 € et 100 000 000 €."
        );
    }

    const cents = goal * 100;

    if (Math.abs(cents - Math.round(cents)) > 0.000001) {
        throw new RangeError(
            "L'objectif fictif ne peut pas dépasser deux décimales."
        );
    }

    values.DonationGoal = goal;
}

// =====================================
// 6. CONSTRUCTION DU JSON
// =====================================

/**
 * Fonction buildBody. Appels directs relevés : Object.fromEntries, new FormData(form).entries, form.querySelector, form.dataset.method?.toUpperCase, Date.now, start.toISOString, new Date( start.getTime() + quickEventDurationMs ).toISOString, start.getTime, normalizeDates, normalizeDonationGoal. Branches if : 4. Retours explicites : 1.
 * @param {*} form Paramètre déclaré (type non inféré).
 */
function buildBody(form) {
    const values = Object.fromEntries(
        new FormData(form).entries()
    );

    delete values.__RequestVerificationToken;

    const category = form.querySelector(
        "[data-event-kind]"
    );

    const simulation = form.querySelector(
        "input[name='IsSimulated']"
    );

    if (category) {
        values.Category = category.value;
    }

    // Valeurs booléennes explicites.
    values.IsOfficial =
        values.IsOfficial === "true";

    values.IsSimulated =
        simulation?.checked === true;

    const isCreate = form.dataset.method?.toUpperCase() === "POST";
    const quickCheckbox = form.querySelector(
        "input[name='IsQuick']"
    );
    const isQuickCreation = isCreate && quickCheckbox?.checked === true;
    const isQuickUpdate = !isCreate && form.dataset.eventQuick === "true";

    if (isCreate) {
        values.IsQuick = isQuickCreation;
    } else {
        // Le mode rapide ne peut pas être changé lors d'une modification.
        delete values.IsQuick;
    }

    if (isQuickCreation) {
        // Indication au client ; le serveur calcule les dates officielles.
        const start = new Date(Date.now() + quickPreparationDurationMs);
        values.StartDate = start.toISOString();
        values.EndDate = new Date(
            start.getTime() + quickEventDurationMs
        ).toISOString();
    } else if (isQuickUpdate) {
        // Un événement rapide conserve ses dates calculées par le serveur.
        delete values.StartDate;
        delete values.EndDate;
    } else {
        normalizeDates(values, isCreate);
    }

    normalizeDonationGoal(values);

    return values;
}

// =====================================
// 7. CHAMPS DES ÉVÉNEMENTS CARITATIFS
// =====================================

/**
 * Fonction updateCharityFields. Appels directs relevés : form.querySelector, causeWrapper?.querySelector, goalWrapper?.querySelector, select.value.toLowerCase. Branches if : 6. Retours explicites : 0.
 * @param {*} form Paramètre déclaré (type non inféré).
 * @param {*} select Paramètre déclaré (type non inféré).
 */
function updateCharityFields(form, select) {
    const causeWrapper = form.querySelector(
        "[data-charity-cause-wrapper]"
    );

    const causeInput = causeWrapper?.querySelector(
        "input[name='CharityCause']"
    );

    const goalWrapper = form.querySelector(
        "[data-charity-goal-wrapper]"
    );

    const goalInput = goalWrapper?.querySelector(
        "input[name='DonationGoal']"
    );

    const simulation = form.querySelector(
        "input[name='IsSimulated']"
    );

    const isCharity =
        select.value.toLowerCase() === "charity";

    const needsGoal =
        isCharity && simulation?.checked === true;

    if (causeWrapper) {
        causeWrapper.hidden = !isCharity;
    }

    if (causeInput) {
        causeInput.required = isCharity;

        if (!isCharity) {
            causeInput.value = "";
        }
    }

    if (goalWrapper) {
        goalWrapper.hidden = !needsGoal;
    }

    if (goalInput) {
        goalInput.required = needsGoal;
        goalInput.min = needsGoal ? "0.01" : "0";

        if (!needsGoal) {
            goalInput.value = "0";
        }
    }
}

/**
 * Fonction initializeCategorySelects. Appels directs relevés : document.querySelectorAll( "select[data-event-kind]" ).forEach, document.querySelectorAll. Branches if : 0. Retours explicites : 0.
 */
function initializeCategorySelects() {
    document.querySelectorAll(
        "select[data-event-kind]"
    ).forEach((select) => {
        const form = select.closest("form");

        if (!form) {
            return;
        }

        const simulation = form.querySelector(
            "input[name='IsSimulated']"
        );

        const update = () => {
            updateCharityFields(form, select);
        };

        select.addEventListener("change", update);
        simulation?.addEventListener("change", update);

        update();
    });
}

// =====================================
// 8. CRÉATION ET MODIFICATION
// =====================================

/**
 * Fonction asynchrone submitEventForm. Appels directs relevés : form.querySelector, form.reportValidity, showStatus, buildBody, sendEventRequest, getToken, saveEventStatus, window.location.reload, errorMessage. Branches if : 2. Retours explicites : 2.
 * @param {*} form Paramètre déclaré (type non inféré).
 */
async function submitEventForm(form) {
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
    showStatus("Enregistrement en cours…");

    try {
        const body = buildBody(form);

        const result = await sendEventRequest(
            form.dataset.endpoint,
            form.dataset.method,
            getToken(form),
            body
        );

        saveEventStatus(
            result?.message ??
            result?.Message ??
            "Événement enregistré."
        );

        window.location.reload();
    } catch (error) {
        showStatus(errorMessage(error));
    } finally {
        button.disabled = false;
    }
}

// =====================================
// 7 bis. CRÉATION RAPIDE (FORMULAIRES POST UNIQUEMENT)
// =====================================

/**
 * Fonction initializeQuickEventForms. Appels directs relevés : document.querySelectorAll( "form[data-event-form][data-method='POST']" ).forEach, document.querySelectorAll. Branches if : 0. Retours explicites : 0.
 */
function initializeQuickEventForms() {
    document.querySelectorAll(
        "form[data-event-form][data-method='POST']"
    ).forEach((form) => {
        const startInput = form.querySelector(
            "[name='StartDate']"
        );
        const endInput = form.querySelector(
            "[name='EndDate']"
        );

        if (!startInput || !endInput) {
            return;
        }

        let checkbox = form.querySelector(
            "input[name='IsQuick']"
        );

        if (!checkbox) {
            const wrapper = document.createElement("div");
            wrapper.className = "form-check my-3";

            const label = document.createElement("label");
            label.className = "form-check-label";

            checkbox = document.createElement("input");
            checkbox.type = "checkbox";
            checkbox.name = "IsQuick";
            checkbox.value = "true";
            checkbox.className = "form-check-input";

            label.append(checkbox, document.createTextNode(
                " Mode rapide (5 min de préparation + 15 min d'événement)"
            ));

            const help = document.createElement("small");
            help.className = "d-block text-body-secondary mt-1";
            help.textContent =
                "Début après cinq minutes de préparation, fin automatique " +
                "quinze minutes plus tard. Le mode normal conserve les dates programmées.";

            wrapper.append(label, help);
            const anchor = startInput.closest(".mb-3, .form-group")
                ?? startInput.parentElement;
            anchor?.parentElement?.insertBefore(wrapper, anchor);
        }

        const dateInputs = [startInput, endInput];
        const savedDisabled = dateInputs.map((input) => input.disabled);
        const nameInput = form.querySelector("[name='Name']");
        const descriptionInput = form.querySelector(
            "[name='Description']"
        );

        const update = () => {
            const isQuick = checkbox.checked;

            dateInputs.forEach((input, index) => {
                input.disabled = isQuick || savedDisabled[index];
            });

            if (isQuick) {
                if (nameInput && !nameInput.value.trim()) {
                    nameInput.value = "Événement de démonstration";
                }

                if (descriptionInput &&
                    !descriptionInput.value.trim()) {
                    descriptionInput.value =
                        "Événement rapide pour tester les fonctionnalités.";
                }
            }
        };

        checkbox.addEventListener("change", update);
        update();
    });
}

/**
 * Fonction initializeEventForms. Appels directs relevés : document.querySelectorAll( "form[data-event-form]" ).forEach, document.querySelectorAll. Branches if : 0. Retours explicites : 0.
 */
function initializeEventForms() {
    document.querySelectorAll(
        "form[data-event-form]"
    ).forEach((form) => {
        form.addEventListener("submit", async (event) => {
            event.preventDefault();
            await submitEventForm(form);
        });
    });
}

// =====================================
// 9. BOUTONS DE PARTICIPATION
// =====================================

/**
 * Fonction updateParticipationButtons. Appels directs relevés : card.querySelector. Branches if : 2. Retours explicites : 0.
 * @param {*} card Paramètre déclaré (type non inféré).
 * @param {*} joined Paramètre déclaré (type non inféré).
 */
function updateParticipationButtons(card, joined) {
    const join = card.querySelector(
        "form[data-method='POST'][data-event-participation]"
    );

    const leave = card.querySelector(
        "form[data-method='DELETE'][data-event-participation]"
    );

    if (join) {
        join.hidden = joined;
    }

    if (leave) {
        leave.hidden = !joined;
    }
}

// =====================================
// 10. ACTUALISATION DES INSCRIPTIONS
// =====================================

/**
 * Fonction asynchrone updateParticipationCount. Appels directs relevés : card.querySelector, sendEventRequest, Number, Number.isSafeInteger, String. Branches if : 3. Retours explicites : 1.
 * @param {*} form Paramètre déclaré (type non inféré).
 * @param {*} card Paramètre déclaré (type non inféré).
 * @param {*} statusOutput Paramètre déclaré (type non inféré).
 */
async function updateParticipationCount(
    form,
    card,
    statusOutput
) {
    const count = card.querySelector(
        "[data-event-registration-count]"
    );

    if (!count) {
        return;
    }

    try {
        const result = await sendEventRequest(
            form.dataset.endpoint,
            "GET"
        );

        const rawCount =
            result?.participantCount ??
            result?.ParticipantCount;

        const participantCount = Number(rawCount);

        if (rawCount == null ||
            !Number.isSafeInteger(participantCount) ||
            participantCount < 0) {
            throw new Error(
                "Compteur de participants invalide."
            );
        }

        count.textContent = String(participantCount);
    } catch {
        if (statusOutput) {
            statusOutput.textContent =
                "Participation enregistrée. " +
                "Le compteur sera actualisé.";
        }
    }
}

// =====================================
// 11. INSCRIPTION ET DÉSINSCRIPTION
// =====================================

/**
 * Fonction asynchrone submitParticipationForm. Appels directs relevés : form.querySelector, form.closest, card.querySelector, sendEventRequest, getToken, updateParticipationButtons, updateParticipationCount, errorMessage. Branches if : 6. Retours explicites : 1.
 * @param {*} form Paramètre déclaré (type non inféré).
 */
async function submitParticipationForm(form) {
    const button = form.querySelector(
        "button[type='submit']"
    );

    const card = form.closest("[data-event-card]");

    if (!button || !card || button.disabled) {
        return;
    }

    const statusOutput = card.querySelector(
        "[data-event-participation-status]"
    );

    button.disabled = true;

    if (statusOutput) {
        statusOutput.textContent =
            "Enregistrement en cours…";
    }

    try {
        const result = await sendEventRequest(
            form.dataset.endpoint,
            form.dataset.method,
            getToken(form)
        );

        const joined = form.dataset.method === "POST";

        updateParticipationButtons(card, joined);

        if (statusOutput) {
            statusOutput.textContent =
                result?.message ??
                result?.Message ??
                "Participation mise à jour.";
        }

        await updateParticipationCount(
            form,
            card,
            statusOutput
        );
    } catch (error) {
        if (statusOutput) {
            if (error?.httpStatus === 401) {
                statusOutput.textContent =
                    "Votre session a expiré. Reconnectez-vous pour participer.";
            } else if (error?.httpStatus === 403) {
                statusOutput.textContent =
                    "Participation refusée : vérifiez les droits de votre compte.";
            } else {
                statusOutput.textContent = errorMessage(error);
            }
        }
    } finally {
        button.disabled = false;
    }
}

/**
 * Fonction initializeParticipationForms. Appels directs relevés : document.querySelectorAll( "form[data-event-participation]" ).forEach, document.querySelectorAll. Branches if : 0. Retours explicites : 0.
 */
function initializeParticipationForms() {
    document.querySelectorAll(
        "form[data-event-participation]"
    ).forEach((form) => {
        form.addEventListener("submit", async (event) => {
            event.preventDefault();
            await submitParticipationForm(form);
        });
    });
}

// =====================================
// 12. SUPPRESSION DES ÉVÉNEMENTS
// =====================================

/**
 * Fonction asynchrone deleteEvent. Appels directs relevés : button.closest, card?.querySelector("h4")?.textContent?.trim, card?.querySelector, window.confirm, showStatus, sendEventRequest, getToken, saveEventStatus, window.location.reload, errorMessage. Branches if : 3. Retours explicites : 3.
 * @param {*} button Paramètre déclaré (type non inféré).
 */
async function deleteEvent(button) {
    if (button.disabled) {
        return;
    }

    const card = button.closest("[data-event-card]");
    const name = card?.querySelector("h4")?.textContent?.trim();
    const confirmation = name
        ? `Supprimer définitivement l'événement « ${name} » ?`
        : "Supprimer définitivement cet événement ?";

    if (!window.confirm(confirmation)) {
        return;
    }

    const form = button.closest("form");

    if (!form) {
        showStatus("Formulaire de sécurité introuvable.");
        return;
    }

    button.disabled = true;
    showStatus("Suppression en cours…");

    try {
        const result = await sendEventRequest(
            button.dataset.endpoint,
            "DELETE",
            getToken(form)
        );

        saveEventStatus(
            result?.message ??
            result?.Message ??
            "Événement supprimé."
        );

        window.location.reload();
    } catch (error) {
        showStatus(errorMessage(error));
    } finally {
        button.disabled = false;
    }
}

/**
 * Fonction initializeEventDeleteButtons. Appels directs relevés : document.querySelectorAll( "button[data-event-delete]" ).forEach, document.querySelectorAll. Branches if : 0. Retours explicites : 0.
 */
function initializeEventDeleteButtons() {
    document.querySelectorAll(
        "button[data-event-delete]"
    ).forEach((button) => {
        button.addEventListener("click", async () => {
            await deleteEvent(button);
        });
    });
}

// =====================================
// 13. ACTUALISATION DES COMPTEURS
// =====================================

/**
 * Fonction updateText. Appels directs relevés : card.querySelector, String. Branches if : 1. Retours explicites : 0.
 * @param {*} card Paramètre déclaré (type non inféré).
 * @param {*} selector Paramètre déclaré (type non inféré).
 * @param {*} value Paramètre déclaré (type non inféré).
 */
function updateText(card, selector, value) {
    const element = card.querySelector(selector);

    if (element && value !== undefined && value !== null) {
        element.textContent = String(value);
    }
}

/**
 * Fonction updateEventCounters. Appels directs relevés : updateText. Branches if : 0. Retours explicites : 0.
 * @param {*} card Paramètre déclaré (type non inféré).
 * @param {*} eventItem Paramètre déclaré (type non inféré).
 */
function updateEventCounters(card, eventItem) {
    const counters = [
        ["[data-event-registration-count]", eventItem.participantCount],
        ["[data-event-players]", eventItem.simulatedPlayersCount],
        ["[data-event-games]", eventItem.simulatedGamesCount],
        ["[data-event-donations]", eventItem.simulatedDonations],
        ["[data-event-goal]", eventItem.donationGoal],
        ["[data-event-donors]", eventItem.simulatedDonorsCount]
    ];

    for (const [selector, value] of counters) {
        updateText(card, selector, value);
    }
}

// =====================================
// 14. PROGRESSION DES COLLECTES FICTIVES
// =====================================

/**
 * Fonction updateDonationProgress. Appels directs relevés : card.querySelector, Number, Number.isFinite, Math.max, Math.min. Branches if : 2. Retours explicites : 2.
 * @param {*} card Paramètre déclaré (type non inféré).
 * @param {*} eventItem Paramètre déclaré (type non inféré).
 */
function updateDonationProgress(card, eventItem) {
    const progress = card.querySelector(
        "[data-event-progress]"
    );

    if (!progress) {
        return;
    }

    const goal = Number(eventItem.donationGoal);
    const donations = Number(eventItem.simulatedDonations);

    if (!Number.isFinite(goal) ||
        !Number.isFinite(donations) ||
        goal <= 0) {
        return;
    }

    progress.max = goal;
    progress.value = Math.max(
        0,
        Math.min(donations, goal)
    );
}

// =====================================
// 15. ÉTAT ET VERROUILLAGE
// =====================================

/**
 * Fonction updateEventStatus. Appels directs relevés : card.querySelector, new Date(eventItem.startDate).getTime, new Date(eventItem.endDate).getTime, Number.isFinite, String, Date.now, new Date( startTime - managementDelay ).toISOString. Branches if : 8. Retours explicites : 1.
 * @param {*} card Paramètre déclaré (type non inféré).
 * @param {*} eventItem Paramètre déclaré (type non inféré).
 */
function updateEventStatus(card, eventItem) {
    const status = card.querySelector("[data-event-status]");
    const participationControls = card.querySelector(
        "[data-event-participation-controls]"
    );

    const startTime = new Date(eventItem.startDate).getTime();
    const endTime = new Date(eventItem.endDate).getTime();

    if (!Number.isFinite(startTime) || !Number.isFinite(endTime)) {
        return;
    }

    // Mise en mémoire des dates remontées par l'API pour les contrôles locaux.
    card.dataset.eventStartAt = eventItem.startDate;
    card.dataset.eventEndAt = eventItem.endDate;
    card.dataset.eventCompleted = String(eventItem.isCompleted === true);
    card.dataset.eventQuick = String(eventItem.isQuick === true);

    const now = Date.now();
    const isQuick = eventItem.isQuick === true;
    const isCompleted = eventItem.isCompleted === true;
    const isFinished = isCompleted || endTime <= now;
    const registrationLocked = !isQuick &&
        startTime <= now + registrationLockDelayMs;
    const managementDelay = isQuick
        ? quickManagementLockDelayMs
        : classicManagementLockDelayMs;
    const managementLocked = startTime <= now + managementDelay;
    card.dataset.eventManagementLockAt = new Date(
        startTime - managementDelay
    ).toISOString();

    if (status) {
        if (isCompleted) {
            status.textContent = "Clôturé";
        } else if (endTime <= now) {
            status.textContent = "Clôture en attente";
        } else if (startTime <= now) {
            status.textContent = "En cours";
        } else if (managementLocked) {
            status.textContent = "Début imminent";
        } else {
            status.textContent = "À venir";
        }
    }

    // Règle de participation inchangée : 5 min en classique, fin en rapide.
    if (participationControls) {
        participationControls.hidden = isFinished || registrationLocked;
    }

    // Les actions de gestion sont strictement fermées avant le début.
    const details = card.querySelector("[data-event-manage-details]");
    if (details) {
        details.hidden = isFinished || managementLocked;
    }
}

/**
 * Fonction updateLocalParticipationLock. Appels directs relevés : card.querySelector, card.querySelectorAll, Date.parse. Branches if : 2. Retours explicites : 1.
 * @param {*} card Paramètre déclaré (type non inféré).
 * @param {*} now Paramètre déclaré (type non inféré).
 */
function updateLocalParticipationLock(card, now) {
    const controls = card.querySelector("[data-event-participation-controls]");
    if (!controls) {
        return;
    }

    const dates = card.querySelectorAll("time[datetime]");
    const start = Date.parse(card.dataset.eventStartAt ?? dates[0]?.dateTime ?? "");
    const end = Date.parse(card.dataset.eventEndAt ?? dates[1]?.dateTime ?? "");
    const isQuick = card.dataset.eventQuick === "true";
    const completed = card.dataset.eventCompleted === "true";

    if (completed || end <= now ||
        (!isQuick && start <= now + registrationLockDelayMs)) {
        controls.hidden = true;
    }
}

// Réévaluer les délais chaque seconde, sans requête API.
/**
 * Fonction updateLocalEventLocks. Appels directs relevés : Date.now, document.querySelectorAll, updateLocalParticipationLock, Date.parse, Number.isFinite, card.querySelector. Branches if : 3. Retours explicites : 1.
 */
function updateLocalEventLocks() {
    if (document.hidden) {
        return;
    }

    const now = Date.now();
    for (const card of document.querySelectorAll("[data-event-card]")) {
        updateLocalParticipationLock(card, now);
        const lockAt = Date.parse(card.dataset.eventManagementLockAt ?? "");
        if (!Number.isFinite(lockAt) || now < lockAt) {
            continue;
        }

        const details = card.querySelector("[data-event-manage-details]");
        if (details) {
            details.hidden = true;
        }
    }
}

// =====================================
// 18. ACTUALISATION D'UNE CARTE
// =====================================

/**
 * Fonction removeUnavailableEventCard. Appels directs relevés : card.remove, cardsContainer.querySelector, document.createElement, cardsContainer.replaceWith. Branches if : 1. Retours explicites : 1.
 * @param {*} card Paramètre déclaré (type non inféré).
 */
function removeUnavailableEventCard(card) {
    const cardsContainer = card.parentElement;

    card.remove();

    if (!cardsContainer ||
        cardsContainer.querySelector("[data-event-card]")) {
        return;
    }

    // La dernière carte a disparu : conserver l'état vide de la page.
    const emptyState = document.createElement("div");
    emptyState.className =
        "rounded-3 text-body-secondary mt-5 border p-4";
    emptyState.textContent = "Aucun événement disponible.";

    cardsContainer.replaceWith(emptyState);
}

/**
 * Fonction asynchrone refreshEventCard. Appels directs relevés : /^\d+$/.test, sendEventRequest, encodeURIComponent, removeUnavailableEventCard, new Date(eventItem.endDate).getTime, Number.isFinite, Date.now, card.closest, window.location.reload, updateEventCounters, updateDonationProgress, updateEventStatus. Branches if : 4. Retours explicites : 2.
 * @param {*} card Paramètre déclaré (type non inféré).
 */
async function refreshEventCard(card) {
    const id = card.dataset.eventId;

    if (!id || !/^\d+$/.test(id)) {
        throw new Error(
            "Identifiant d'événement invalide."
        );
    }

    let eventItem;

    try {
        eventItem = await sendEventRequest(
            `${eventApiRoot}/${encodeURIComponent(id)}`,
            "GET"
        );
    } catch (error) {
        // Une absence confirmée par l'API signifie que cette carte
        // ne doit plus rester affichée. Ne jamais la retirer pour
        // une erreur réseau, 401, 403 ou 500.
        if (error?.httpStatus === 404 ||
            error?.httpStatus === 410) {
            removeUnavailableEventCard(card);
            return;
        }

        throw error;
    }

    if (!eventItem || typeof eventItem !== "object") {
        throw new Error(
            "Réponse d'actualisation invalide."
        );
    }

    // Si un événement actif vient de se terminer, recharger la page
    // pour le déplacer dans l'onglet « Terminés » sans perdre les
    // fonctionnalités existantes. Le serveur garde l'autorité sur la clôture.
    const endTime = new Date(eventItem.endDate).getTime();
    const hasEnded = Number.isFinite(endTime) && endTime <= Date.now();
    const isCurrentCard = card.closest(
        '[data-event-list-panel="current"]'
    ) !== null;

    if (isCurrentCard && (eventItem.isCompleted === true || hasEnded)) {
        window.location.reload();
        return;
    }

    updateEventCounters(card, eventItem);
    updateDonationProgress(card, eventItem);
    updateEventStatus(card, eventItem);
}

// =====================================
// 19. ACTUALISATION AUTOMATIQUE
// =====================================

let isRefreshing = false;
let refreshErrorShown = false;

/**
 * Fonction canRefreshEventCard. Appels directs relevés : card.closest. Branches if : 0. Retours explicites : 1.
 * @param {*} card Paramètre déclaré (type non inféré).
 */
function canRefreshEventCard(card) {
    return card.isConnected &&
        !card.closest("[hidden]");
}

/**
 * Fonction asynchrone refreshEventBatches. Appels directs relevés : cards .slice(index, index + eventRefreshBatchSize) .filter, cards .slice, Promise.allSettled, batch.map, results.push, refreshEventBatches. Branches if : 1. Retours explicites : 2.
 * @param {*} cards Paramètre déclaré (type non inféré).
 * @param {*} index Paramètre déclaré (type non inféré).
 * @param {*} results Paramètre déclaré (type non inféré).
 */
async function refreshEventBatches(cards, index = 0, results = []) {
    if (document.hidden || index >= cards.length) {
        return results;
    }

    const batch = cards
        .slice(index, index + eventRefreshBatchSize)
        .filter(canRefreshEventCard);

    const batchResults = await Promise.allSettled(
        batch.map(refreshEventCard)
    );

    results.push(...batchResults);

    return refreshEventBatches(
        cards,
        index + eventRefreshBatchSize,
        results
    );
}

/**
 * Fonction asynchrone refreshEvents. Appels directs relevés : [...document.querySelectorAll("[data-event-card]")] .filter, document.querySelectorAll, refreshEventBatches, results.some, showStatus. Branches if : 4. Retours explicites : 2.
 */
async function refreshEvents() {
    if (isRefreshing || document.hidden) {
        return;
    }

    const cards = [...document.querySelectorAll("[data-event-card]")]
        .filter(canRefreshEventCard);

    if (cards.length === 0) {
        return;
    }

    isRefreshing = true;

    try {
        const results = await refreshEventBatches(cards);

        const hasFailures = results.some(
            (result) => result.status === "rejected"
        );

        if (hasFailures && !refreshErrorShown) {
            showStatus(
                "Certaines informations n'ont pas pu être actualisées."
            );

            refreshErrorShown = true;
        }

        if (!hasFailures && refreshErrorShown) {
            showStatus("");
            refreshErrorShown = false;
        }
    } finally {
        isRefreshing = false;
    }
}

// =====================================
// 20. NAVIGATION COMPACTE DES ÉVÉNEMENTS
// =====================================

const eventCategoryKey = "esportify-event-category";
const eventCategories = new Set(["official", "community", "finished"]);

/**
 * Fonction saveEventCategory. Appels directs relevés : sessionStorage.setItem. Branches if : 0. Retours explicites : 0.
 * @param {*} category Paramètre déclaré (type non inféré).
 */
function saveEventCategory(category) {
    try {
        sessionStorage.setItem(eventCategoryKey, category);
    } catch {
        // La navigation reste fonctionnelle sans sessionStorage.
    }
}

/**
 * Fonction readEventCategory. Appels directs relevés : sessionStorage.getItem, eventCategories.has. Branches if : 2. Retours explicites : 2.
 * @param {*} serverFilter Paramètre déclaré (type non inféré).
 */
function readEventCategory(serverFilter) {
    let category = "official";
    try {
        const saved = sessionStorage.getItem(eventCategoryKey);
        if (eventCategories.has(saved)) {
            category = saved;
        }
    } catch {
        // Conserver la catégorie par défaut.
    }

    if (serverFilter === "community" || serverFilter === "official") {
        return serverFilter;
    }

    return category;
}

/**
 * Fonction updateEventTabButtons. Appels directs relevés : button.classList.toggle, button.setAttribute, String. Branches if : 0. Retours explicites : 0.
 * @param {*} buttons Paramètre déclaré (type non inféré).
 * @param {*} category Paramètre déclaré (type non inféré).
 */
function updateEventTabButtons(buttons, category) {
    for (const button of buttons) {
        const selected = button.dataset.eventTab === category;
        button.classList.toggle("btn-warning", selected);
        button.classList.toggle("btn-outline-warning", !selected);
        button.setAttribute("aria-pressed", String(selected));
    }
}

/**
 * Fonction setEventPanelVisible. Appels directs relevés : aucun appel direct relevé. Branches if : 1. Retours explicites : 1.
 * @param {*} panel Paramètre déclaré (type non inféré).
 * @param {*} visible Paramètre déclaré (type non inféré).
 */
function setEventPanelVisible(panel, visible) {
    if (!panel) {
        return;
    }
    panel.hidden = !visible;
    panel.style.display = visible ? "" : "none";
}

/**
 * Fonction displayEventCards. Appels directs relevés : panel.querySelectorAll, panel.querySelector. Branches if : 3. Retours explicites : 1.
 * @param {*} panel Paramètre déclaré (type non inféré).
 * @param {*} category Paramètre déclaré (type non inféré).
 */
function displayEventCards(panel, category) {
    if (!panel) {
        return;
    }

    let visibleCount = 0;
    for (const card of panel.querySelectorAll("[data-event-card]")) {
        const visible = category === "finished" ||
            card.dataset.eventCategory === category;
        card.hidden = !visible;
        card.style.display = visible ? "" : "none";
        if (visible) {
            visibleCount += 1;
        }
    }

    const empty = panel.querySelector("[data-event-empty]");
    if (empty) {
        empty.hidden = visibleCount !== 0;
    }
}

/**
 * Fonction displayEventList. Appels directs relevés : setEventPanelVisible, currentPanel.querySelector, displayEventCards. Branches if : 2. Retours explicites : 0.
 * @param {*} currentPanel Paramètre déclaré (type non inféré).
 * @param {*} finishedPanel Paramètre déclaré (type non inféré).
 * @param {*} category Paramètre déclaré (type non inféré).
 */
function displayEventList(currentPanel, finishedPanel, category) {
    const isFinished = category === "finished";
    setEventPanelVisible(currentPanel, !isFinished);
    setEventPanelVisible(finishedPanel, isFinished);

    if (!isFinished && currentPanel) {
        const title = currentPanel.querySelector("[data-event-list-title]");
        if (title) {
            title.textContent = category === "official"
                ? "Événements officiels"
                : "Événements communautaires";
        }
    }

    displayEventCards(isFinished ? finishedPanel : currentPanel, category);
}

/**
 * Fonction showEventCreationForm. Appels directs relevés : form.style.removeProperty, form.style.setProperty. Branches if : 1. Retours explicites : 1.
 * @param {*} form Paramètre déclaré (type non inféré).
 * @param {*} category Paramètre déclaré (type non inféré).
 */
function showEventCreationForm(form, category) {
    const visible = form.dataset.eventCreateKind === category;
    form.hidden = !visible;
    if (visible) {
        form.style.removeProperty("display");
    } else {
        form.style.setProperty("display", "none", "important");
    }
    return visible;
}

/**
 * Fonction displayEventCreation. Appels directs relevés : createPanel.querySelectorAll, showEventCreationForm, setEventPanelVisible, createPanel.querySelector. Branches if : 3. Retours explicites : 1.
 * @param {*} createPanel Paramètre déclaré (type non inféré).
 * @param {*} category Paramètre déclaré (type non inféré).
 */
function displayEventCreation(createPanel, category) {
    if (!createPanel) {
        return;
    }

    let hasCreation = false;
    for (const form of createPanel.querySelectorAll("[data-event-create-kind]")) {
        const visible = showEventCreationForm(form, category);
        hasCreation ||= visible;
        // Ne pas court-circuiter les autres formulaires : ils doivent être masqués.
    }

    setEventPanelVisible(createPanel, hasCreation);
    if (!hasCreation) {
        createPanel.open = false;
    }

    const summary = createPanel.querySelector("summary");
    if (summary && hasCreation) {
        summary.textContent = category === "official"
            ? "Créer un événement officiel"
            : "Créer un événement communautaire";
    }
}

/**
 * Fonction initializeEventCategories. Appels directs relevés : document.querySelector, navigation.querySelectorAll, navigation.querySelector, buttons.forEach, displayCategory, eventCategories.has, readEventCategory. Branches if : 1. Retours explicites : 1.
 */
function initializeEventCategories() {
    const navigation = document.querySelector("[data-event-navigation]");
    if (!navigation) {
        return;
    }

    const buttons = [...navigation.querySelectorAll("[data-event-tab]")];
    const currentPanel = document.querySelector(
        "[data-event-list-panel='current']"
    );
    const finishedPanel = document.querySelector(
        "[data-event-list-panel='finished']"
    );
    const createPanel = document.querySelector("[data-event-create-section]");
    const allEventsUrl = navigation.querySelector("[data-event-all-url]")?.href;
    const serverFilter = navigation.dataset.serverFilter;
    const serverPaged = navigation.dataset.serverPaged === "true";
    const activeTab = navigation.dataset.activeTab;

    /**
     * Fonction displayCategory. Appels directs relevés : eventCategories.has, saveEventCategory, url.searchParams.set, new URL(window.location.href).searchParams.get, window.location.assign, updateEventTabButtons, displayEventList, displayEventCreation. Branches if : 4. Retours explicites : 3.
     * @param {*} category Paramètre déclaré (type non inféré).
     */
    function displayCategory(category) {
        if (!eventCategories.has(category)) {
            return;
        }

        // Le serveur ne charge qu'une catégorie par requête :
        // changer d'onglet doit demander les données au serveur.
        if (serverPaged && category !== activeTab) {
            saveEventCategory(category);
            const url = new URL(allEventsUrl ?? "/Evenements", window.location.origin);
            url.searchParams.set("tab", category);
            url.searchParams.set("page", "1");
            const size = new URL(window.location.href).searchParams.get("pageSize");
            if (size === "20" || size === "50") {
                url.searchParams.set("pageSize", size);
            }
            window.location.assign(url.pathname + url.search);
            return;
        }

        // Compatibilité avec les anciennes URL filtrées non paginées.
        if (!serverPaged && serverFilter !== "all" && allEventsUrl) {
            saveEventCategory(category);
            window.location.assign(allEventsUrl);
            return;
        }

        updateEventTabButtons(buttons, category);
        displayEventList(currentPanel, finishedPanel, category);
        displayEventCreation(createPanel, category);
        saveEventCategory(category);
    }

    buttons.forEach((button, index) => {
        button.addEventListener("click", () => {
            displayCategory(button.dataset.eventTab);
        });

        button.addEventListener("keydown", (event) => {
            let nextIndex;
            switch (event.key) {
                case "ArrowRight":
                    nextIndex = (index + 1) % buttons.length;
                    break;
                case "ArrowLeft":
                    nextIndex = (index + buttons.length - 1) % buttons.length;
                    break;
                case "Home":
                    nextIndex = 0;
                    break;
                case "End":
                    nextIndex = buttons.length - 1;
                    break;
                default:
                    return;
            }
            event.preventDefault();
            const target = buttons[nextIndex];
            displayCategory(target.dataset.eventTab);
            target.focus();
        });
    });

    displayCategory(serverPaged && eventCategories.has(activeTab)
        ? activeTab
        : readEventCategory(serverFilter));
}

// =====================================
// 21. INITIALISATION
// =====================================

restoreEventStatus();

initializeEventCategories();
initializeCategorySelects();
initializeQuickEventForms();
initializeEventForms();
initializeEventDeleteButtons();
initializeParticipationForms();

if (document.querySelector("[data-event-card]")) {
    window.setTimeout(refreshEvents, 0);

    window.setInterval(
        refreshEvents,
        refreshIntervalMs
    );

    // Le serveur reste l'autorité : ce timer ne fait que masquer
    // les contrôles dès l'expiration des délais.
    updateLocalEventLocks();
    window.setInterval(updateLocalEventLocks, 1000);

    document.addEventListener(
        "visibilitychange",
        () => {
            if (!document.hidden) {
                updateLocalEventLocks();
                window.setTimeout(refreshEvents, 0);
            }
        }
    );
}