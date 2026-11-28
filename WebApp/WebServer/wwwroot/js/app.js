import { api } from "./api.js";
import {
    EMPTY_SLOT, MAX_TEAM_COUNT, MAX_TEAM_SIZE, MATCH_CONFIGS, PLAYER_COLORS,
    getMatchConfig, setPlayerColors, getPlayerColors, assignDefaultColors, pickColor, NO_START_POSITION, getStartPositionCount, assignDefaultStartPositions, resetStartPositions, pickStartPosition, isMapCompatible, pickRandomHeroName, createDefaultMatch, applyMatchMode,
    addTeam, removeTeam, setTeamSize, addPlayer, swapSlots, trimEmptySlots, getPlayerNames, validate,
} from "./match.js";

const NAME_CANDIDATE_COUNT = 5;
const NOT_FOUND_IMAGE_URL = "/shared/Images/NotFound.png";
const START_ICON_URL = "/shared/Images/start_icon/"; // base.png, label_A.png ~ label_F.png (the color plate is in style.css).
const STRATEGIC_POINT_ICON_URLS = {
    requisition: "/shared/Images/point_requisition.png",
    power: "/shared/Images/point_power.png",
    victoryPoint: "/shared/Images/point_victory.png",
};
const UNSAVED_CHANGES_MESSAGE = "저장되지 않은 데이터가 있습니다. 저장 하시겠습니까?";
const OVERLAY_NOT_CONNECTED_MESSAGE = "The overlay is not connected.";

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
    overlayStatus: { connected: false, missedHeartbeats: 0, maxMissedHeartbeats: 0 }, // see api.watchOverlayStatus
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
        showOverlayIndicator(el("span", { id: "overlayIndicator", className: "overlay-indicator" })),
        languageSelect,
    );
}

/**
 * The match setup: preset tabs, then the settings (starting with the preset actions) and the teams of the selected preset side by side.
 * Applying the match to the overlay is under the teams, at the right, its bottom on the settings' bottom.
 */
function renderSetupView() {
    return el("main", { className: "setup" },
        renderPresetTabs(),
        el("div", { className: "workspace" },
            el("aside", { className: "settings" },
                renderPresetActions(),
                renderGeneralSettings(),
                renderMapSelector(),
            ),
            el("div", { className: "team-area" },
                renderTeams(),
                showOverlayStatus(el("button", { id: "applyButton", className: "apply primary", textContent: "Apply to Overlay", onclick: () => run(startMatch) })),
            ),
        ),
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
            MATCH_CONFIGS.filter((config) => !config.hidden).map((config) => el("button", {
                className: (config.mode === match.matchMode) ? "selected" : "",
                textContent: config.label,
                onclick: () => {
                    if (config.mode !== match.matchMode)
                        edit((draft) => {
                            applyMatchMode(draft, config.mode);
                            resetStartPositions(draft, state.content); // A new team layout.
                        });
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
 * Game mode buttons, the map dropdown and its minimap preview. Lists the maps the match can be played on (see isMapCompatible):
 * the match mode comes first, picking a map does not change it. The selected map stays listed, marked incompatible, if it no longer fits.
 */
function renderMapSelector() {
    const match = state.draft;
    const selectedMap = state.content.maps.find((map) => map.name === match.mapName);
    const selectedMapIncompatible = (selectedMap !== undefined) && !isMapCompatible(selectedMap, match);
    const compatibleMaps = state.content.maps.filter((map) => isMapCompatible(map, match));
    const listedMaps = (selectedMapIncompatible)
        ? [selectedMap, ...compatibleMaps]
        : compatibleMaps;

    const select = el("select", {
        onchange: (event) => edit((draft) => {
            draft.mapName = event.target.value;
            resetStartPositions(draft, state.content); // Start positions are the map's.
        }),
    },
        el("option", { value: "", textContent: "Choose the map" }),
        listedMaps.map((map) => el("option", {
            value: map.name,
            textContent: ((map === selectedMap) && selectedMapIncompatible) ? `${mapLabel(map)} (incompatible)` : mapLabel(map),
            className: ((map === selectedMap) && selectedMapIncompatible) ? "incompatible" : "",
        })),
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
        renderMapPreview(selectedMap, selectedMapIncompatible),
    );
}

// The shown map preview, kept across renders while its map stays: a new one reloads its images, and its points blink until they are sized.
let mapPreview = { map: null, element: null };

/**
 * The map preview of the map (see createMapPreview), reused while the map stays. Marked if the map does not fit the match.
 * A start marker taken by a player is filled by the player's colour; a free one keeps the dark grey.
 */
function renderMapPreview(map, incompatible) {
    if (mapPreview.map !== map)
        mapPreview = { map: map, element: createMapPreview(map) };

    mapPreview.element.classList.toggle("incompatible", incompatible);

    const players = state.draft.players.filter((player) => (player !== null) && (player.startPosition !== NO_START_POSITION));
    const positionColors = new Map(players.map((player) => [player.startPosition, PLAYER_COLORS.find((color) => color.key === player.color).hex]));
    mapPreview.element.querySelectorAll(".color-plate").forEach((plate, position) => plate.style.backgroundColor = positionColors.get(position) ?? "");

    return mapPreview.element;
}

/**
 * The minimap with its points, as the map data editor shows them: strategic points by their type, and the start points above them,
 * lettered A, B, C... in their order. A point is placed by its U/V, and sized as its icon is drawn on the minimap's own pixels,
 * so the points scale with the preview. Without a map, the "not found" image.
 */
function createMapPreview(map) {
    const preview = el("div", { className: "map-preview" },
        el("img", {
            className: "minimap",
            draggable: false,
            src: (map === undefined) ? NOT_FOUND_IMAGE_URL : map.minimapUrl,
            alt: (map === undefined) ? state.draft.mapName : displayName(map),
            onload: (event) => preview.style.setProperty("--map-pixels", event.target.naturalWidth),
        }),
    );
    if (map === undefined)
        return preview;

    for (const strategicPoint of map.strategicPoints) {
        const iconUrl = STRATEGIC_POINT_ICON_URLS[strategicPoint.type];
        if (iconUrl !== undefined)
            preview.append(placePoint(el("img", { className: "point", src: iconUrl, onload: sizeByIcon }), strategicPoint));
    }

    map.startPoints.forEach((startPoint, index) => preview.append(placePoint(renderStartMarker(index), startPoint)));

    return preview;
}

/**
 * The start location marker of the index, from Shared/Images/start_icon: the base, the color plate (dark grey; a player's colour
 * when taken, see renderMapPreview), and the letter (A, B, C...).
 */
function renderStartMarker(index) {
    const marker = el("div", { className: "point start-point" },
        el("img", { src: `${START_ICON_URL}base.png`, onload: (event) => marker.style.setProperty("--icon-pixels", event.target.naturalWidth) }),
        el("div", { className: "color-plate" }),
        el("img", { src: `${START_ICON_URL}label_${startPositionLabel(index)}.png` }),
    );

    return marker;
}

/**
 * Centers the marker on the point, by its U/V on the minimap.
 */
function placePoint(marker, point) {
    marker.style.left = `${point.u * 100}%`;
    marker.style.top = `${point.v * 100}%`;

    return marker;
}

/**
 * Sizes a point's icon by its own pixels (see .point in style.css), once it is loaded.
 */
function sizeByIcon(event) {
    event.target.style.setProperty("--icon-pixels", event.target.naturalWidth);

    return;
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
            el("div", { className: (match.usingScoreBoard) ? "score" : "score hidden" }, // Hidden, not removed: the header keeps its height.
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
            onclick: (event) => togglePicker(event.currentTarget, "images", imageEntries(state.content.factions, (item) => item.symbolUrl, player.factionName, (picked) => edit(() => {
                player.factionName = picked.name;
                player.heroName = pickRandomHeroName(picked);
            }))),
        }, el("img", { src: (faction === undefined) ? "" : (faction.symbolUrl ?? ""), alt: (faction === undefined) ? player.factionName : displayName(faction) })),
        el("button", {
            className: "loadout",
            title: (hero === undefined) ? player.heroName : displayName(hero),
            disabled: (faction === undefined),
            onclick: (event) => togglePicker(event.currentTarget, "images", imageEntries(faction.heroes, (item) => item.portraitUrl, player.heroName, (picked) => edit(() => player.heroName = picked.name))),
        }, el("img", { src: (hero === undefined) ? "" : hero.portraitUrl, alt: (hero === undefined) ? player.heroName : displayName(hero) })),
        renderStartPositionButton(player),
        renderColorButton(player),
        renderNameInput(player),
    );

    return card;
}

/**
 * The player's start position box: its letter (A, B, C...), given by the default rule or picked (see assignDefaultStartPositions).
 * Clicking it drops down every start position of the map; one another player has is exchanged with them (see pickStartPosition).
 */
function renderStartPositionButton(player) {
    const positionCount = getStartPositionCount(state.draft, state.content);

    return el("button", {
        className: "start-position-button",
        title: "Start Position",
        textContent: (player.startPosition === NO_START_POSITION) ? "-" : startPositionLabel(player.startPosition),
        onclick: (event) => togglePicker(event.currentTarget, "start-positions", [...Array(positionCount).keys()].map((position) => ({
            title: `Start Position ${startPositionLabel(position)}`,
            selected: (position === player.startPosition),
            content: startPositionLabel(position),
            onPick: () => edit((draft) => pickStartPosition(draft, player, position)),
        }))),
    });
}

/**
 * Returns the letter of the start position: A, B, C... as the map's start markers.
 */
function startPositionLabel(position) {
    return String.fromCharCode(65 + position);
}

/**
 * The player colour box: its colour, given by the default rule or picked (see assignDefaultColors).
 * Clicking it drops down every colour; one another player has is exchanged with them (see pickColor). Each is a box filled by its colour,
 * its name the tooltip.
 */
function renderColorButton(player) {
    const color = getPlayerColors(state.draft).get(player.playerIndex);

    return el("button", {
        className: "color-button",
        title: color.label,
        onclick: (event) => togglePicker(event.currentTarget, "colors", PLAYER_COLORS.map((candidate) => ({
            title: candidate.label,
            selected: (candidate === color),
            content: el("span", { className: "swatch", style: `background: ${candidate.hex}` }),
            onPick: () => edit((draft) => pickColor(draft, player, candidate.key)),
        }))),
    }, el("span", { className: "swatch", style: `background: ${color.hex}` }));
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
 * Save, Reset and Delete of the preset.
 */
function renderPresetActions() {
    return el("div", { className: "actions" },
        el("button", { id: "saveButton", textContent: "Save", disabled: !state.dirty, onclick: () => run(saveDraft) }),
        el("button", { textContent: "Reset", onclick: () => selectPreset(state.presetIndex) }),
        el("button", { className: "danger", textContent: "Delete", onclick: () => run(deletePreset) }),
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
 * Opens a picker under the anchor, or closes it if the anchor's picker is already open.
 * Its kind ("images", "colors") is its style; each entry is a button: { title, selected, content, onPick }.
 */
function togglePicker(anchor, kind, entries) {
    const wasOpen = (pickerAnchor === anchor);
    closePicker();
    if (wasOpen)
        return;

    picker = el("div", { className: `picker ${kind}` },
        entries.map((entry) => el("button", {
            className: (entry.selected) ? "selected" : "",
            title: entry.title,
            onclick: () => {
                closePicker();
                entry.onPick();
            },
        }, entry.content)),
    );
    pickerAnchor = anchor;
    placeUnder(picker, anchor);

    return;
}

/**
 * Picker entries of named items, each its image labeled with its name.
 */
function imageEntries(items, getImageUrl, selectedName, onPick) {
    return items.map((item) => ({
        title: displayName(item),
        selected: (item.name === selectedName),
        content: [
            el("img", { src: getImageUrl(item) ?? "", alt: displayName(item) }),
            el("span", { textContent: displayName(item) }),
        ],
        onPick: () => onPick(item),
    }));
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
 * Loads the content, the player palette, presets, known names and settings, then shows the first preset, and watches the overlay's
 * connection. Players saved without a colour or a start position get the default ones.
 * A default preset is created if none has been saved yet.
 */
async function initialize() {
    const [content, playerPalette, presets, knownNames, settings] = await Promise.all([
        api.getContent(),
        api.getPlayerPalette(),
        api.getPresets(),
        api.getKnownNames(),
        api.getSettings(),
    ]);
    [state.content, state.presets, state.knownNames, state.settings] = [content, presets, knownNames, settings];
    setPlayerColors(playerPalette.colors);

    for (const preset of state.presets) { // Presets saved before player colours and start positions.
        assignDefaultColors(preset);
        assignDefaultStartPositions(preset, state.content);
    }

    if (state.presets.length === 0) {
        state.presets.push(createDefaultMatch(state.content));
        state.presets = await api.savePresets(state.presets);
    }

    selectPreset(0);
    api.watchOverlayStatus(setOverlayStatus);

    return;
}

/**
 * Keeps the overlay's status, and shows it on the Apply to Overlay button and the indicator.
 */
function setOverlayStatus(status) {
    state.overlayStatus = status;
    const applyButton = document.getElementById("applyButton");
    if (applyButton !== null)
        showOverlayStatus(applyButton);

    const indicator = document.getElementById("overlayIndicator");
    if (indicator !== null)
        showOverlayIndicator(indicator);

    return;
}

/**
 * Shows the overlay's status on the indicator: "Overlay Connected" (green dot), "Overlay Connection unstable (n/m)" while
 * heartbeats are missed (the dot turns from green toward red by n/m), or "Overlay Offline" (red dot).
 */
function showOverlayIndicator(indicator) {
    const { connected, missedHeartbeats, maxMissedHeartbeats } = state.overlayStatus;
    const unstable = connected && (missedHeartbeats > 0);

    indicator.style.setProperty("--instability", (connected) ? (missedHeartbeats / maxMissedHeartbeats) : 1);
    indicator.textContent = (!connected)
        ? "Overlay Offline"
        : (unstable) ? `Overlay Connection unstable (${missedHeartbeats}/${maxMissedHeartbeats})` : "Overlay Connected";

    return indicator;
}

/**
 * Enables the Apply to Overlay button only while the overlay is connected (unstable too); disabled, its tooltip tells why.
 */
function showOverlayStatus(applyButton) {
    applyButton.disabled = !state.overlayStatus.connected;
    applyButton.title = (state.overlayStatus.connected) ? "" : OVERLAY_NOT_CONNECTED_MESSAGE;

    return applyButton;
}

window.addEventListener("beforeunload", (event) => {
    if (state.dirty)
        event.preventDefault();
});

run(initialize);
