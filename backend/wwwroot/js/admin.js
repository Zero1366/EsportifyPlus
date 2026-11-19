"use strict";

// =====================================
// 1. CONFIGURATION
// =====================================

const adminStatusElement = document.querySelector("#admin-status");
const STATUS_KEY = "esportify-admin-status";

const INTEGER_FIELDS = {
    MaxPlayers: {
        min: 2,
        max: 128,
        optional: false,
        label: "Le nombre maximal de joueurs"
    },
    TeamOneScore: {
        min: 0,
        max: 2147483647,
        optional: false,
        label: "Le score de la première équipe"
    },
    TeamTwoScore: {
        min: 0,
        max: 2147483647,
        optional: false,
        label: "Le score de la deuxième équipe"
    },
    MatchDurationMinutes: {
        min: 1,
        max: 1440,
        optional: true,
        label: "La durée du match"
    },
    RoundsPlayed: {
        min: 1,
        max: 1000,
        optional: true,
        label: "Le nombre de manches"
    }
};

// =====================================
// 2. MESSAGES ADMINISTRATEUR
// =====================================

function showAdminStatus(message) {
    if (adminStatusElement) {
        adminStatusElement.textContent = message;
    }
}

function readSavedStatus() {
    try {
        return sessionStorage.getItem(STATUS_KEY);
    } catch {
        return null;
    }
}

function saveStatus(message) {
    try {
        sessionStorage.setItem(STATUS_KEY, message);
    } catch {
        // Le stockage peut être indisponible.
    }
}

function restoreStatus() {
    const message = readSavedStatus();

    if (!message) {
        return;
    }

    showAdminStatus(message);

    try {
        sessionStorage.removeItem(STATUS_KEY);
    } catch {
        // L'affichage du message reste possible.
    }
}

// =====================================
// 3. VALIDATION DES ENDPOINTS
// =====================================

function validateAdminEndpoint(endpoint) {
    if (typeof endpoint !== "string" ||
        !endpoint.startsWith("/api/") ||
        endpoint.startsWith("//")) {
        throw new Error("Adresse API invalide.");
    }

    const url = new URL(endpoint, window.location.origin);

    if (url.origin !== window.location.origin ||
        !url.pathname.startsWith("/api/") ||
        url.hash) {
        throw new Error("Adresse API non autorisée.");
    }

    return url.pathname + url.search;
}

function getAntiforgeryToken(form) {
    return form?.querySelector(
        "input[name='__RequestVerificationToken']"
    )?.value;
}

function getErrorMessage(error) {
    return error instanceof Error
        ? error.message
        : "Une erreur est survenue.";
}

// =====================================
// 4. REQUÊTES API
// =====================================

async function parseResponse(response) {
    if (response.status === 204) {
        return null;
    }

    const contentType =
        response.headers.get("content-type") ?? "";

    if (!contentType.includes("application/json")) {
        return null;
    }

    return response.json().catch(() => null);
}

async function sendRequest(endpoint, method, token, body) {
    const allowedMethods = ["POST", "PUT", "DELETE"];

    if (!allowedMethods.includes(method)) {
        throw new Error("Méthode HTTP non autorisée.");
    }

    if (!token) {
        throw new Error("Jeton de sécurité manquant.");
    }

    const headers = {
        "X-CSRF-TOKEN": token,
        Accept: "application/json"
    };

    const options = {
        method,
        headers,
        credentials: "same-origin"
    };

    if (body !== undefined) {
        headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(body);
    }

    const response = await fetch(
        validateAdminEndpoint(endpoint),
        options
    );

    const result = await parseResponse(response);

    if (!response.ok) {
        throw new Error(
            result?.message ??
            result?.Message ??
            "Action impossible. Vérifiez les données et réessayez."
        );
    }

    return result;
}

async function getRequest(endpoint, signal) {
    const response = await fetch(
        validateAdminEndpoint(endpoint),
        {
            method: "GET",
            credentials: "same-origin",
            signal,
            headers: {
                Accept: "application/json"
            }
        }
    );

    const result = await parseResponse(response);

    if (!response.ok) {
        throw new Error(
            result?.message ??
            result?.Message ??
            "Impossible de charger les données."
        );
    }

    return result;
}

// =====================================
// 5. VALIDATION DES NOMBRES
// =====================================

function convertInteger(value, config) {
    const rawValue = String(value).trim();

    if (rawValue === "") {
        if (config.optional) {
            return null;
        }

        throw new Error(
            `${config.label} est obligatoire.`
        );
    }

    const number = Number(rawValue);

    if (!Number.isSafeInteger(number) ||
        number < config.min ||
        number > config.max) {
        throw new RangeError(
            `${config.label} doit être compris entre ` +
            `${config.min} et ${config.max}.`
        );
    }

    return number;
}

// =====================================
// 6. PRÉPARATION DES DONNÉES
// =====================================

function buildRequestBody(form) {
    const values = Object.fromEntries(
        new FormData(form).entries()
    );

    delete values.__RequestVerificationToken;

    // Transmission explicite des booléens.
    form.querySelectorAll(
        "input[type='checkbox'][name]"
    ).forEach((checkbox) => {
        values[checkbox.name] = checkbox.checked;
    });

    // Validation des champs numériques.
    for (const [field, config] of Object.entries(INTEGER_FIELDS)) {
        if (Object.hasOwn(values, field)) {
            values[field] = convertInteger(
                values[field],
                config
            );
        }
    }

    // Conversion d'une date locale vers UTC.
    if (Object.hasOwn(values, "StartDate")) {
        const date = new Date(values.StartDate);

        if (Number.isNaN(date.getTime())) {
            throw new TypeError(
                "La date du tournoi est invalide."
            );
        }

        values.StartDate = date.toISOString();
    }

    // Champ MVP facultatif.
    if (Object.hasOwn(values, "MvpPlayerName")) {
        if (typeof values.MvpPlayerName !== "string") {
            throw new TypeError("Le champ MVP doit être un texte.");
        }

        const mvp = values.MvpPlayerName.trim();

        if (mvp.length > 100) {
            throw new RangeError(
                "Le pseudonyme du MVP ne peut pas dépasser 100 caractères."
            );
        }

        values.MvpPlayerName = mvp || null;
    }

    return values;
}

// =====================================
// 7. EXÉCUTION DES ACTIONS
// =====================================

async function executeAction(button, action) {
    if (!button || button.disabled) {
        return;
    }

    button.disabled = true;

    try {
        const result = await action();

        saveStatus(
            result?.message ??
            result?.Message ??
            "Opération effectuée."
        );

        window.location.reload();
    } catch (error) {
        showAdminStatus(getErrorMessage(error));
    } finally {
        button.disabled = false;
    }
}

// =====================================
// 8. FORMULAIRES ADMINISTRATEUR
// =====================================

function confirmCompletion(form) {
    if (!Object.hasOwn(form.dataset, "confirmCompletion")) {
        return true;
    }

    return window.confirm(
        "Confirmer la validation définitive du résultat ? " +
        "Cette action est irréversible et le tournoi sera archivé."
    );
}

async function submitAdminForm(form) {
    const token = getAntiforgeryToken(form);

    if (!token) {
        throw new Error("Jeton CSRF manquant.");
    }

    const body = Object.hasOwn(form.dataset, "json")
        ? buildRequestBody(form)
        : undefined;

    return sendRequest(
        form.dataset.endpoint,
        form.dataset.method,
        token,
        body
    );
}

function initializeAdminForms() {
    document.querySelectorAll(
        "form[data-admin-api]"
    ).forEach((form) => {
        form.addEventListener("submit", async (event) => {
            event.preventDefault();

            if (!form.reportValidity()) {
                return;
            }

            if (!confirmCompletion(form)) {
                return;
            }

            const button = form.querySelector(
                "button[type='submit']"
            );

            await executeAction(
                button,
                () => submitAdminForm(form)
            );
        });
    });
}

// =====================================
// 9. SUPPRESSION DES ÉLÉMENTS
// =====================================

function initializeDeleteButtons() {
    document.querySelectorAll(
        "button[data-admin-delete]"
    ).forEach((button) => {
        button.addEventListener("click", async () => {
            if (button.disabled) {
                return;
            }

            const form = button.closest("form");

            if (!form) {
                showAdminStatus(
                    "Formulaire de suppression introuvable."
                );
                return;
            }

            const token = getAntiforgeryToken(form);

            if (!token) {
                showAdminStatus("Jeton CSRF manquant.");
                return;
            }

            const note = button.closest("li")?.querySelector("h3")?.textContent?.trim();
            const isNote = button.dataset.endpoint?.startsWith("/api/project-notes/");
            const prompt = isNote && note
                ? `Supprimer définitivement la note « ${note} » ?`
                : "Confirmer la suppression définitive ?";

            if (!window.confirm(prompt)) {
                return;
            }

            await executeAction(
                button,
                () => sendRequest(
                    button.dataset.endpoint,
                    "DELETE",
                    token
                )
            );
        });
    });
}

// =====================================
// 10. CONSTRUCTION DU TABLEAU UTILISATEURS
// =====================================

function createCell(value) {
    const cell = document.createElement("td");

    cell.className = "px-3 py-3";
    cell.textContent = value == null
        ? ""
        : String(value);

    return cell;
}

function createEmptyRow(message) {
    const row = document.createElement("tr");
    const cell = createCell(message);

    cell.colSpan = 5;
    row.append(cell);

    return row;
}

function normalizeUsersResponse(result) {
    if (!result || !Array.isArray(result.items)) {
        throw new TypeError("Format de la réponse paginée non reconnu.");
    }

    const page = Number(result.page);
    const pageSize = Number(result.pageSize);
    const total = Number(result.total);
    const totalPages = Number(result.totalPages);

    if (!Number.isSafeInteger(page) || page < 1 ||
        !Number.isSafeInteger(pageSize) || pageSize < 1 ||
        !Number.isSafeInteger(total) || total < 0 ||
        !Number.isSafeInteger(totalPages) || totalPages < 0) {
        throw new TypeError("Pagination invalide dans la réponse du serveur.");
    }

    return { users: result.items, page, pageSize, total, totalPages };
}

// =====================================
// 11. GESTION DES COMPTES UTILISATEURS
// =====================================

function initializeAdminUsers() {
    const tableBody = document.querySelector("[data-admin-users]");
    const usersStatusElement = document.querySelector("#admin-users-status");
    const searchInput = document.querySelector("#admin-users-search");
    const pageSizeSelect = document.querySelector("#admin-users-page-size");
    const summary = document.querySelector("#admin-users-summary");
    const token = document.querySelector(
        "#admin-users-antiforgery input[name='__RequestVerificationToken']"
    )?.value;

    if (!tableBody || !usersStatusElement || !searchInput ||
        !pageSizeSelect || !summary) {
        return;
    }

    const endpoint = tableBody.dataset.endpoint;
    const table = tableBody.closest("table");
    const deletionEndpoint = "/api/admin/users";
    let currentPage = 1;
    let totalPages = 0;
    let requestVersion = 0;
    let activeRequest = null;
    let searchTimeout = null;

    const showMessage = (message) => {
        usersStatusElement.textContent = message;
    };

    const pagination = document.createElement("div");
    pagination.className = "d-flex align-items-center flex-wrap gap-3 mt-3";

    const previousButton = document.createElement("button");
    previousButton.type = "button";
    previousButton.className = "btn btn-outline-warning px-3 py-2";
    previousButton.textContent = "Précédent";

    const pageIndicator = document.createElement("span");
    pageIndicator.className = "small text-light";
    pageIndicator.setAttribute("aria-live", "polite");

    const nextButton = document.createElement("button");
    nextButton.type = "button";
    nextButton.className = "btn btn-outline-warning px-3 py-2";
    nextButton.textContent = "Suivant";

    pagination.append(previousButton, pageIndicator, nextButton);
    pagination.hidden = true;
    table?.parentElement?.after(pagination);

    function createUserRow(user) {
        const row = document.createElement("tr");
        row.className = "border-bottom border-secondary";

        const userRoles = Array.isArray(user.roles) ? user.roles : [];
        const roles = userRoles.join(", ");
        const isProtectedAdmin = userRoles.some(
            role => typeof role === "string" &&
                role.trim().toLowerCase() === "admin"
        );

        const values = [
            user.displayName,
            user.email,
            roles,
            user.emailConfirmed ? "Confirmée" : "Non confirmée"
        ];

        for (const value of values) {
            row.append(createCell(value));
        }

        const actionCell = document.createElement("td");
        actionCell.className = "px-3 py-3";

        if (isProtectedAdmin) {
            const protectedLabel = document.createElement("span");
            protectedLabel.className = "small text-light";
            protectedLabel.textContent = "Compte Admin protégé";
            actionCell.append(protectedLabel);
            row.append(actionCell);
            return row;
        }

        const deleteButton = document.createElement("button");
        deleteButton.type = "button";
        deleteButton.className = "btn btn-outline-warning btn-sm";
        deleteButton.textContent = "Supprimer";
        deleteButton.setAttribute(
            "aria-label", `Supprimer le compte ${user.email ?? ""}`
        );

        deleteButton.addEventListener("click", async () => {
            if (deleteButton.disabled) {
                return;
            }
            if (!token) {
                showMessage("Jeton CSRF manquant. Rechargez la page.");
                return;
            }
            if (!user.id) {
                showMessage("Identifiant du compte manquant.");
                return;
            }
            if (!window.confirm(
                `Supprimer définitivement le compte ${user.email ?? ""} ?`
            )) {
                return;
            }

            deleteButton.disabled = true;
            try {
                // La route de suppression n'est PAS /users/paged/{id}.
                await sendRequest(
                    `${deletionEndpoint}/${encodeURIComponent(user.id)}`,
                    "DELETE",
                    token
                );
                await loadUsers(currentPage);
                showMessage("Compte supprimé.");
            } catch (error) {
                showMessage(getErrorMessage(error));
            } finally {
                deleteButton.disabled = false;
            }
        });

        actionCell.append(deleteButton);
        row.append(actionCell);
        return row;
    }

    function buildUsersUrl(page) {
        const url = new URL(
            validateAdminEndpoint(endpoint),
            window.location.origin
        );
        const pageSize = Number(pageSizeSelect.value);
        if (![50, 100, 150, 300].includes(pageSize)) {
            throw new RangeError("Taille de page non autorisée.");
        }

        url.searchParams.set("page", String(page));
        url.searchParams.set("pageSize", String(pageSize));
        const search = searchInput.value.trim();
        if (search) {
            url.searchParams.set("search", search);
        }

        return { requestUrl: url.pathname + url.search, search };
    }

    function displayUsers(data, search) {
        tableBody.replaceChildren();
        if (data.users.length === 0) {
            tableBody.append(createEmptyRow("Aucun compte utilisateur."));
        } else {
            for (const user of data.users) {
                tableBody.append(createUserRow(user));
            }
        }

        const first = data.total === 0 ? 0 : (data.page - 1) * data.pageSize + 1;
        const last = data.total === 0 ? 0 : Math.min(
            data.page * data.pageSize, data.total
        );
        summary.textContent = search
            ? `${data.total} compte(s) trouvé(s) — affichage ${first} à ${last}.`
            : `${data.total} compte(s) au total — affichage ${first} à ${last}.`;

        pagination.hidden = data.totalPages <= 1;
        pageIndicator.textContent =
            `Page ${data.totalPages === 0 ? 0 : data.page} sur ${data.totalPages}`;
        previousButton.disabled = data.page <= 1;
        nextButton.disabled = data.page >= data.totalPages;
    }

    async function loadUsers(page = 1) {
        // Ignorer les réponses périmées pendant la recherche et la navigation.
        activeRequest?.abort();
        const controller = new AbortController();
        activeRequest = controller;
        const version = ++requestVersion;

        previousButton.disabled = true;
        nextButton.disabled = true;
        showMessage("Chargement des comptes…");

        try {
            const { requestUrl, search } = buildUsersUrl(page);
            const result = await getRequest(
                requestUrl,
                controller.signal
            );
            if (version !== requestVersion) {
                return;
            }

            const data = normalizeUsersResponse(result);
            // Après suppression de la dernière entrée de la page, revenir
            // à la dernière page existante au lieu d'afficher une fausse page vide.
            if (data.totalPages > 0 && page > data.totalPages) {
                await loadUsers(data.totalPages);
                return;
            }

            currentPage = data.page;
            totalPages = data.totalPages;
            displayUsers(data, search);
            showMessage("");
        } catch (error) {
            if (controller.signal.aborted) {
                return;
            }
            showMessage(getErrorMessage(error));
        } finally {
            if (activeRequest === controller) {
                activeRequest = null;
            }
        }
    }

    previousButton.addEventListener("click", () => {
        if (currentPage > 1) {
            void loadUsers(currentPage - 1);
        }
    });
    nextButton.addEventListener("click", () => {
        if (currentPage < totalPages) {
            void loadUsers(currentPage + 1);
        }
    });
    pageSizeSelect.addEventListener("change", () => {
        void loadUsers(1);
    });
    searchInput.addEventListener("input", () => {
        if (searchTimeout !== null) {
            clearTimeout(searchTimeout);
        }
        searchTimeout = setTimeout(() => {
            searchTimeout = null;
            void loadUsers(1);
        }, 300);
    });

    void loadUsers(1);
}

// =====================================
// 12. NAVIGATION COMPTES / NOTES
// =====================================

function initializeAdminNavigation() {
    const navigation = document.querySelector("[data-admin-navigation]");
    const panels = [...document.querySelectorAll("[data-admin-panel]")];

    if (!navigation || panels.length !== 2) {
        return;
    }

    const buttons = [...navigation.querySelectorAll("[data-admin-tab]")];
    if (buttons.length !== 2) {
        return;
    }

    const sectionKey = "esportify-admin-section";
    const validSections = new Set(["users", "notes"]);

    function showSection(section) {
        if (!validSections.has(section)) {
            return;
        }

        for (const button of buttons) {
            const selected = button.dataset.adminTab === section;
            button.classList.toggle("btn-warning", selected);
            button.classList.toggle("btn-outline-warning", !selected);
            button.setAttribute("aria-pressed", String(selected));
        }

        for (const panel of panels) {
            const selected = panel.dataset.adminPanel === section;
            panel.hidden = !selected;
            panel.style.display = selected ? "" : "none";
        }

        try {
            sessionStorage.setItem(sectionKey, section);
        } catch {
            // La navigation reste fonctionnelle sans stockage.
        }
    }

    for (const button of buttons) {
        button.addEventListener("click", () => {
            showSection(button.dataset.adminTab);
        });
    }

    let selectedSection = "users";
    try {
        const savedSection = sessionStorage.getItem(sectionKey);
        if (validSections.has(savedSection)) {
            selectedSection = savedSection;
        }
    } catch {
        // Utiliser la rubrique par défaut.
    }

    if (window.location.hash === "#admin-notes") {
        selectedSection = "notes";
    } else if (window.location.hash === "#admin-users") {
        selectedSection = "users";
    }

    showSection(selectedSection);
}

// =====================================
// 13. INITIALISATION
// =====================================

restoreStatus();
initializeAdminForms();
initializeDeleteButtons();
initializeAdminUsers();
initializeAdminNavigation();