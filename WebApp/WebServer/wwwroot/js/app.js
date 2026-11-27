import { api } from "./api.js";
import {
    EMPTY_SLOT, MAX_TEAM_COUNT, MAX_TEAM_SIZE, MATCH_CONFIGS,
    getMatchConfig, isMapCompatible, pickRandomHeroName, createDefaultMatch, applyMatchMode,
    addTeam, removeTeam, setTeamSize, addPlayer, swapSlots, trimEmptySlots, getPlayerNames, validate,
} from "./match.js";

const NAME_CANDIDATE_COUNT = 5;
const NOT_FOUND_IMAGE_URL = "/shared/Images/NotFound.png";
const UNSAVED_CHANGES_MESSAGE = "저장되지 않은 데이터가 있습니다. 저장 하시겠습니까?";

// Languages of the content names, in the order of their "names" in the content files.
const LANGUAGES = ["English", "한국어"];

const state = {
    content: null,      // game modes, maps, factions and heroes from the content folder
    presets: [],        // the saved presets
    presetIndex: 0,
    draft: null,        // copy of the selected preset, being edited
    dirty: false,       // the draft has unsaved changes
    knownNames: [],
    settings: { language: 0 },
    view: "setup",      // "setup" | "players"
};

const root = document.getElementById("app");
const messageElement = document.getElementById("message");


// ---------------------------------------------------------------- DOM helpers

/**
 * Creates an element. Props are assigned as element properties; `on{event}` props are added as event listeners.
 * Null and false children are skipped, so children can be conditional.
 */
function el(tag, props = {}, ...children) {
    const element = document.createElement(tag);
    for (const [key, value] of Object.entries(props)) {
        if (key.startsWith("on"))
            element.addEventListener(key.slice(2), value);
        else
            element[key] = value;
    }

    element.append(...children.flat().filter((child) => (child !== null) && (child !== false)));

    return element;
}

/**
 * Shows a message for a few seconds.
 */
function showMessage(text, isError = false) {
    messageElement.textContent = text;
    messageElement.className = (isError) ? "message error" : "message";
    clearTimeout(showMessage.timer);
    showMessage.timer = setTimeout(() => messageElement.classList.add("hidden"), 3000); // Keeps its style while fading out.

    return;
}

/**
 * Runs the action, and shows its error instead of failing silently.
 */
async function run(action) {
    try {
        await action();
    } catch (error) {
        showMessage(error.message, true);
    }

    return;
}


// ---------------------------------------------------------------- Presets

/**
 * Starts editing a copy of the preset. Its match mode is applied again, which restores
 * the empty slots of a fixed team size (removed when a match starts).
 */
function selectPreset(index) {
    state.presetIndex = index;
    state.draft = structuredClone(state.presets[index]);
    applyMatchMode(state.draft, state.draft.matchMode);
    state.dirty = false;
    render();

    return;
}

/**
 * Marks the draft as changed. Only updates the save button, so a text field being typed in keeps its focus.
 */
function markDirty() {
    state.dirty = true;
    document.getElementById("saveButton").disabled = false;

    return;
}

/**
 * Saves the draft into its preset, adds its player names to the known names, and continues editing the saved preset.
 */
async function saveDraft() {
    state.presets[state.presetIndex] = structuredClone(state.draft);
    state.presets = await api.savePresets(state.presets);
    state.knownNames = await api.mergeKnownNames(getPlayerNames(state.draft));
    selectPreset(state.presetIndex);

    return;
}

/**
 * Runs the action which leaves the draft. If the draft has unsaved changes, asks to save it first;
 * it is saved only if it is valid. Declining keeps the draft and cancels the action.
 */
async function leaveDraft(action) {
    if (!state.dirty) {
        await action();
        return;
    }

    if (!confirm(UNSAVED_CHANGES_MESSAGE))
        return;

    const error = validate(state.draft, state.content);
    if (error !== null) {
        showMessage(error, true);
        return;
    }

    await saveDraft();
    await action();

    return;
}

/**
 * Adds a default preset and selects it.
 */
async function createPreset() {
    state.presets.push(createDefaultMatch(state.content));
    state.presets = await api.savePresets(state.presets);
    selectPreset(state.presets.length - 1);

    return;
}

/**
 * Deletes the selected preset. A default preset is created if it was the last one.
 */
async function deletePreset() {
    if (!confirm(`'${state.presets[state.presetIndex].title}' 프리셋을 삭제하시겠습니까?`))
        return;

    state.presets.splice(state.presetIndex, 1);
    if (state.presets.length === 0)
        state.presets.push(createDefaultMatch(state.content));

    state.presets = await api.savePresets(state.presets);
    selectPreset(Math.min(state.presetIndex, state.presets.length - 1));

    return;
}

/**
 * Validates the draft, removes its empty slots, and saves it.
 */
async function startMatch() {
    const error = validate(state.draft, state.content);
    if (error !== null) {
        showMessage(error, true);
        return;
    }

    trimEmptySlots(state.draft);
    await saveDraft();
    // TODO: Tell the overlay to start this preset (WebSocket link).
    showMessage("Saved. Starting the match on the overlay comes with the overlay link.");

    return;
}

/**
 * Applies an edit to the draft, marks it changed, and redraws.
 */
function edit(change) {
    change(state.draft);
    render();
    markDirty();

    return;
}


// ---------------------------------------------------------------- Rendering

/**
 * Redraws the whole page from the state.
 */
function render() {
    closePicker();
    closeNameCandidates();

    root.replaceChildren(
        renderNavigation(),
        (state.view === "setup") ? renderSetupView() : renderPlayersView(),
    );

    return;
}

/**
 * Returns the content item's name in the selected language. Falls back to English, then to its folder name.
 */
function displayName(item) {
    return item.names[state.settings.language] || item.names[0] || item.name;
}

/**
 * Tabs switching between the match setup and the known player list, and the language of the content names.
 */
function renderNavigation() {
    const views = [
        { view: "setup", label: "Match Setup" },
        { view: "players", label: "Player List" },
    ];

    const languageSelect = el("select", {
        className: "language",
        onchange: (event) => run(async () => {
            state.settings = await api.saveSettings({ ...state.settings, language: Number(event.target.value) });
            render();
        }),
    }, LANGUAGES.map((label, index) => el("option", { value: index, textContent: label })));
    languageSelect.value = state.settings.language;

    return el("nav", { className: "navigation" },
        views.map((item) => el("button", {
            className: (item.view === state.view) ? "selected" : "",
            textContent: item.label,
            onclick: () => {
                state.view = item.view;
                render();
            },
        })),
        languageSelect,
    );
}

/**
 * The match setup: preset tabs, the settings and the teams of the selected preset side by side, and its actions.
 */
function renderSetupView() {
    return el("main", { className: "setup" },
        renderPresetTabs(),
        el("div", { className: "workspace" },
            el("aside", { className: "settings" },
                renderGeneralSettings(),
                renderMapSelector(),
            ),
            renderTeams(),
        ),
        renderActions(),
    );
}

/**
 * One tab per preset, and a tab creating a new preset.
 */
function renderPresetTabs() {
    return el("div", { className: "preset-tabs" },
        state.presets.map((preset, index) => el("button", {
            className: (index === state.presetIndex) ? "selected" : "",
            textContent: preset.title || "(untitled)",
            disabled: (index === state.presetIndex),
            onclick: () => run(() => leaveDraft(async () => selectPreset(index))),
        })),
        el("button", { className: "new-preset", textContent: "+", title: "New preset", onclick: () => run(() => leaveDraft(createPreset)) }),
    );
}

/**
 * Title, match mode and scoreboard usage.
 */
function renderGeneralSettings() {
    const match = state.draft;

    return el("div", { className: "general" },
        el("label", { className: "field" },
            el("span", { textContent: "Match Title" }),
            el("input", {
                type: "text",
                value: match.title,
                placeholder: "PresetName",
                oninput: (event) => {
                    match.title = event.target.value;
                    markDirty();
                },
            }),
        ),
        el("div", { className: "match-modes" },
            MATCH_CONFIGS.map((config) => el("button", {
                className: (config.mode === match.matchMode) ? "selected" : "",
                textContent: config.label,
                onclick: () => {
                    if (config.mode !== match.matchMode)
                        edit((draft) => applyMatchMode(draft, config.mode));
                },
            })),
        ),
        el("label", { className: "checkbox" },
            el("input", {
                type: "checkbox",
                checked: match.usingScoreBoard,
                onchange: (event) => edit((draft) => draft.usingScoreBoard = event.target.checked),
            }),
            el("span", { textContent: "Use ScoreBoard" }),
        ),
    );
}

/**
 * Returns the map's name with its game mode and player count, e.g. `Cinder's Pit (Annihilation, 2)`.
 */
function mapLabel(map) {
    const gameMode = state.content.gameModes.find((candidate) => candidate.name === map.gameMode);
    const gameModeName = (gameMode === undefined) ? map.gameMode : displayName(gameMode);

    return `${displayName(map)} (${gameModeName}, ${map.maxPlayerCount})`;
}

/**
 * Game mode buttons, the map dropdown and its minimap preview. Lists the maps compatible with the match (see isMapCompatible);
 * the selected map stays listed, marked incompatible, if it no longer fits.
 */
function renderMapSelector() {
    const match = state.draft;
    const selectedMap = state.content.maps.find((map) => map.name === match.mapName);
    const compatibleMaps = state.content.maps.filter((map) => isMapCompatible(map, match));
    const selectedMapIncompatible = (selectedMap !== undefined) && !compatibleMaps.includes(selectedMap);

    const select = el("select", { onchange: (event) => edit((draft) => draft.mapName = event.target.value) },
        el("option", { value: "", textContent: "Choose the map" }),
        (selectedMapIncompatible) && el("option", { value: selectedMap.name, textContent: `${mapLabel(selectedMap)} (incompatible)`, className: "incompatible" }),
        compatibleMaps.map((map) => el("option", { value: map.name, textContent: mapLabel(map) })),
    );
    select.value = (selectedMap === undefined) ? "" : selectedMap.name;

    return el("div", { className: "map-selector" },
        el("div", { className: "game-modes" },
            state.content.gameModes.map((gameMode) => el("button", {
                className: (gameMode.name === match.gameMode) ? "selected" : "",
                textContent: displayName(gameMode),
                onclick: () => {
                    if (gameMode.name !== match.gameMode)
                        edit((draft) => draft.gameMode = gameMode.name);
                },
            })),
        ),
        el("label", { className: "field" }, el("span", { textContent: "Select Map" }), select),
        el("img", {
            className: (selectedMapIncompatible) ? "map-preview incompatible" : "map-preview",
            src: (selectedMap === undefined) ? NOT_FOUND_IMAGE_URL : selectedMap.minimapUrl,
            alt: (selectedMap === undefined) ? match.mapName : displayName(selectedMap),
        }),
    );
}

/**
 * The team editors, and the button adding a team when the match mode does not fix the team count.
 */
function renderTeams() {
    const match = state.draft;
    const config = getMatchConfig(match.matchMode);
    const canAddTeam = (config.teamCount === -1) && (match.teams.length < MAX_TEAM_COUNT);

    return el("section", { className: "teams" },
        match.teams.map((team, teamIndex) => renderTeam(team, teamIndex)),
        (canAddTeam) && el("button", { className: "add-team", textContent: "Add Team", onclick: () => edit(addTeam) }),
    );
}

/**
 * A team: name and score, its slots, and the team and slot adjustments allowed by the match mode.
 */
function renderTeam(team, teamIndex) {
    const match = state.draft;
    const config = getMatchConfig(match.matchMode);
    const fixedTeamCount = (config.teamCount > 0);
    const fixedTeamSize = (config.teamSize > 0);

    return el("div", { className: "team" },
        el("div", { className: "team-header" },
            el("span", { className: "team-name", textContent: `Team ${teamIndex + 1}` }),
            (match.usingScoreBoard) && el("div", { className: "score" },
                el("button", { textContent: "▼", title: "Score -1", onclick: () => edit(() => team.score--) }),
                el("span", { textContent: team.score }),
                el("button", { textContent: "▲", title: "Score +1", onclick: () => edit(() => team.score++) }),
            ),
        ),
        el("div", { className: "slots" },
            team.playerIndices.map((playerIndex, slotIndex) => renderSlot(teamIndex, slotIndex, playerIndex)),
        ),
        (!fixedTeamSize || !fixedTeamCount) && el("div", { className: "team-footer" },
            (!fixedTeamSize) && el("div", { className: "slot-count" },
                el("span", { textContent: "Slots" }),
                el("button", {
                    textContent: "-",
                    disabled: (team.playerIndices.length <= 1),
                    onclick: () => edit((draft) => setTeamSize(draft, teamIndex, team.playerIndices.length - 1)),
                }),
                el("button", {
                    textContent: "+",
                    disabled: (team.playerIndices.length >= MAX_TEAM_SIZE),
                    onclick: () => edit((draft) => setTeamSize(draft, teamIndex, team.playerIndices.length + 1)),
                }),
            ),
            (!fixedTeamCount) && el("button", { className: "remove-team danger", textContent: "Remove Team", onclick: () => edit((draft) => removeTeam(draft, teamIndex)) }),
        ),
    );
}

/**
 * A player slot: the player card, or a button adding a player. Player cards are dropped here to swap slots.
 */
function renderSlot(teamIndex, slotIndex, playerIndex) {
    const slot = el("div", {
        className: "slot",
        ondragover: (event) => {
            event.preventDefault();
            slot.classList.add("drop-target");
        },
        ondragleave: () => slot.classList.remove("drop-target"),
        ondrop: (event) => {
            event.preventDefault();
            const source = JSON.parse(event.dataTransfer.getData("application/json"));
            const target = { teamIndex: teamIndex, slotIndex: slotIndex };
            const sameSlot = (source.teamIndex === target.teamIndex) && (source.slotIndex === target.slotIndex);
            if (sameSlot) {
                slot.classList.remove("drop-target");
                return;
            }

            edit((draft) => swapSlots(draft, source, target));
        },
    });

    if (playerIndex === EMPTY_SLOT)
        slot.append(el("button", { className: "add-player", textContent: "Add Player", onclick: () => edit((draft) => addPlayer(draft, teamIndex, slotIndex, state.content)) }));
    else
        slot.append(renderPlayerCard(state.draft.players[playerIndex], teamIndex, slotIndex));

    return slot;
}

/**
 * A player: drag handle, faction and hero pickers, and the name field.
 */
function renderPlayerCard(player, teamIndex, slotIndex) {
    const faction = state.content.factions.find((candidate) => candidate.name === player.factionName);
    const hero = (faction === undefined) ? undefined : faction.heroes.find((candidate) => candidate.name === player.heroName);
    const card = el("div", { className: "player-card" });

    card.append(
        el("span", {
            className: "drag-handle",
            textContent: "☰",
            title: "Drag to another slot",
            draggable: true,
            ondragstart: (event) => {
                event.dataTransfer.setData("application/json", JSON.stringify({ teamIndex: teamIndex, slotIndex: slotIndex }));
                event.dataTransfer.setDragImage(card, 0, 0);
            },
        }),
        el("button", {
            className: "loadout",
            title: (faction === undefined) ? player.factionName : displayName(faction),
            onclick: (event) => togglePicker(event.currentTarget, state.content.factions, (item) => item.symbolUrl, player.factionName, (picked) => edit(() => {
                player.factionName = picked.name;
                player.heroName = pickRandomHeroName(picked);
            })),
        }, el("img", { src: (faction === undefined) ? "" : (faction.symbolUrl ?? ""), alt: (faction === undefined) ? player.factionName : displayName(faction) })),
        el("button", {
            className: "loadout",
            title: (hero === undefined) ? player.heroName : displayName(hero),
            disabled: (faction === undefined),
            onclick: (event) => togglePicker(event.currentTarget, faction.heroes, (item) => item.portraitUrl, player.heroName, (picked) => edit(() => player.heroName = picked.name)),
        }, el("img", { src: (hero === undefined) ? "" : hero.portraitUrl, alt: (hero === undefined) ? player.heroName : displayName(hero) })),
        renderNameInput(player),
    );

    return card;
}

/**
 * The player name field, suggesting known names while typing.
 */
function renderNameInput(player) {
    const input = el("input", {
        type: "text",
        className: "player-name",
        value: player.name,
        placeholder: "Player Name",
        oninput: () => {
            player.name = input.value;
            markDirty();
            showNameCandidates(input, player);
        },
        onfocus: () => showNameCandidates(input, player),
        onblur: () => closeNameCandidates(),
    });

    return input;
}

/**
 * Save, Reset, Delete and Start Match.
 */
function renderActions() {
    return el("div", { className: "actions" },
        el("button", { id: "saveButton", textContent: "Save", disabled: !state.dirty, onclick: () => run(saveDraft) }),
        el("button", { textContent: "Reset", onclick: () => selectPreset(state.presetIndex) }),
        el("button", { className: "danger", textContent: "Delete", onclick: () => run(deletePreset) }),
        el("button", { className: "primary", textContent: "Start Match", onclick: () => run(startMatch) }),
    );
}

/**
 * The known player names, with a search field and a delete button per name.
 */
function renderPlayersView() {
    const list = el("ul", { className: "known-names" });
    const search = el("input", {
        type: "search",
        placeholder: "Enter Search Keyword",
        oninput: () => renderKnownNames(list, search.value),
    });
    renderKnownNames(list, "");

    return el("main", { className: "players" }, search, list);
}

/**
 * Fills the list with the known names matching the keyword (all of them if the keyword is empty).
 */
function renderKnownNames(list, keyword) {
    const names = (keyword === "") ? state.knownNames : findNameCandidates(keyword, Infinity);

    list.replaceChildren(...names.map((name) => el("li", {},
        el("span", { textContent: name }),
        el("button", {
            className: "danger",
            textContent: "X",
            title: "Delete",
            onclick: () => run(async () => {
                state.knownNames = await api.removeKnownName(name);
                renderKnownNames(list, keyword);
            }),
        }),
    )));

    return;
}


// ---------------------------------------------------------------- Pickers

let picker = null;          // the open picker element
let pickerAnchor = null;    // the button which opened it

/**
 * Opens a picker of images under the anchor, or closes it if the anchor's picker is already open.
 */
function togglePicker(anchor, items, getImageUrl, selectedName, onPick) {
    const wasOpen = (pickerAnchor === anchor);
    closePicker();
    if (wasOpen)
        return;

    picker = el("div", { className: "picker" },
        items.map((item) => el("button", {
            className: (item.name === selectedName) ? "selected" : "",
            title: displayName(item),
            onclick: () => {
                closePicker();
                onPick(item);
            },
        }, el("img", { src: getImageUrl(item) ?? "", alt: displayName(item) }))),
    );
    pickerAnchor = anchor;
    placeUnder(picker, anchor);

    return;
}

/**
 * Closes the open picker, if any.
 */
function closePicker() {
    if (picker !== null)
        picker.remove();

    picker = null;
    pickerAnchor = null;

    return;
}

/**
 * Closes the picker when clicking outside of it and its anchor.
 */
document.addEventListener("mousedown", (event) => {
    const insidePicker = (picker !== null) && (picker.contains(event.target) || pickerAnchor.contains(event.target));
    if (!insidePicker)
        closePicker();
});


// ---------------------------------------------------------------- Name auto-completion

let nameCandidates = null;  // the open candidate list element

/**
 * Finds known names containing the keyword, ignoring case: names starting with it first, then the others.
 */
function findNameCandidates(keyword, count) {
    if (keyword === "")
        return [];

    const lowerKeyword = keyword.toLowerCase();
    const prefixMatches = state.knownNames.filter((name) => name.toLowerCase().startsWith(lowerKeyword));
    const otherMatches = state.knownNames.filter((name) => !name.toLowerCase().startsWith(lowerKeyword) && name.toLowerCase().includes(lowerKeyword));

    return prefixMatches.concat(otherMatches).slice(0, count);
}

/**
 * Shows the known names matching the field's text under it. Picking one sets the player's name.
 */
function showNameCandidates(input, player) {
    closeNameCandidates();

    const candidates = findNameCandidates(input.value, NAME_CANDIDATE_COUNT);
    if (candidates.length === 0)
        return;

    nameCandidates = el("ul", { className: "name-candidates" },
        candidates.map((name) => el("li", {
            textContent: name,
            onmousedown: (event) => {
                event.preventDefault(); // Keeps the focus in the field.
                input.value = name;
                player.name = name;
                markDirty();
                closeNameCandidates();
            },
        })),
    );
    placeUnder(nameCandidates, input);
    nameCandidates.style.width = `${input.offsetWidth}px`;

    return;
}

/**
 * Closes the candidate list, if any.
 */
function closeNameCandidates() {
    if (nameCandidates !== null)
        nameCandidates.remove();

    nameCandidates = null;

    return;
}

/**
 * Shows the floating element right under the anchor.
 */
function placeUnder(element, anchor) {
    const rect = anchor.getBoundingClientRect();
    element.style.left = `${rect.left + window.scrollX}px`;
    element.style.top = `${rect.bottom + window.scrollY}px`;
    document.body.append(element);

    return;
}


// ---------------------------------------------------------------- Startup

/**
 * Loads the content, presets, known names and settings, then shows the first preset.
 * A default preset is created if none has been saved yet.
 */
async function initialize() {
    [state.content, state.presets, state.knownNames, state.settings] = await Promise.all([api.getContent(), api.getPresets(), api.getKnownNames(), api.getSettings()]);

    if (state.presets.length === 0) {
        state.presets.push(createDefaultMatch(state.content));
        state.presets = await api.savePresets(state.presets);
    }

    selectPreset(0);

    return;
}

window.addEventListener("beforeunload", (event) => {
    if (state.dirty)
        event.preventDefault();
});

run(initialize);
