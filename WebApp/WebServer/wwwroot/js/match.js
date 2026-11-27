// Match setup rules and edits, on the data format the overlay reads (MatchData).
// Empty player slots are EMPTY_SLOT in team.playerIndices. Removed players are null in match.players.

export const EMPTY_SLOT = -1;
export const NO_START_POSITION = -1; // A player's start position until it is given (see assignDefaultStartPositions).
export const MAX_TEAM_COUNT = 8;
export const MAX_TEAM_SIZE = 4;
export const DEFAULT_GAME_MODE = "Annihilation"; // A new preset's game mode (a name in GameModes.json).

// Same flags as the overlay's MatchMode enum.
export const MatchMode = {
    OneOnOne: 0b00001,
    TwoOnTwo: 0b00010,
    ThreeOnThree: 0b00100,
    FourOnFour: 0b01000,
    FreeForAll: 0b10000,
    Free: 0b11111,
};

// Match modes in display order. A teamCount or teamSize of -1 is not fixed by the mode. A hidden mode has no button.
export const MATCH_CONFIGS = [
    { mode: MatchMode.OneOnOne, label: "1v1", teamCount: 2, teamSize: 1 },
    { mode: MatchMode.TwoOnTwo, label: "2v2", teamCount: 2, teamSize: 2 },
    { mode: MatchMode.ThreeOnThree, label: "3v3", teamCount: 2, teamSize: 3 },
    { mode: MatchMode.FourOnFour, label: "4v4", teamCount: 2, teamSize: 4, hidden: true }, // Hidden for now.
    { mode: MatchMode.FreeForAll, label: "FFA", teamCount: -1, teamSize: 1 },
    { mode: MatchMode.Free, label: "Free", teamCount: -1, teamSize: -1 },
];

// The game's player colours (in-game colour settings). A player's colour is one of these keys, given by the default rule when the player
// is added (see assignDefaultColors), then changed only by picking another. Ally 5 is the same colour as Player in the game.
export const PLAYER_COLORS = [
    { key: "player", label: "Player", hex: "#5CB4E5" },
    { key: "coopPlayer", label: "Co-op Player", hex: "#D9D76D" },
    { key: "enemy1", label: "Enemy 1", hex: "#D72A1E" },
    { key: "enemy2", label: "Enemy 2", hex: "#E10074" },
    { key: "enemy3", label: "Enemy 3", hex: "#901ED7" },
    { key: "enemy4", label: "Enemy 4", hex: "#E7D11D" },
    { key: "enemy5", label: "Enemy 5", hex: "#E7811D" },
    { key: "ally1", label: "Ally 1", hex: "#C2E55C" },
    { key: "ally2", label: "Ally 2", hex: "#6AE491" },
    { key: "ally3", label: "Ally 3", hex: "#00DAC4" },
    { key: "ally4", label: "Ally 4", hex: "#00C9E3" },
    { key: "ally5", label: "Ally 5", hex: "#5CB4E5" },
];

/**
 * Returns the config of the given match mode.
 */
export function getMatchConfig(mode) {
    return MATCH_CONFIGS.find((config) => config.mode === mode);
}

/**
 * Returns the total number of player slots, which must fit the map's start points.
 */
export function getSlotCount(match) {
    return match.teams.reduce((slotCount, team) => slotCount + team.playerIndices.length, 0);
}

/**
 * Returns whether the map can be played by the match. The match mode comes first, then the map:
 *   game mode   : the map's is the match's.
 *   match mode  : the map's default is the match's (see getMapMatchMode). Free plays any map (e.g. a 1v1 on a 3v3 map).
 *   player slots: exactly as many start points in a team match (1v1 ~ 4v4), at least as many in FFA and Free.
 */
export function isMapCompatible(map, match) {
    const slotCount = getSlotCount(match);
    const matchModeFitted = (match.matchMode === MatchMode.Free) || (getMapMatchMode(map) === match.matchMode);
    const playerCountFitted = (getMatchConfig(match.matchMode).teamCount === -1)
        ? (map.maxPlayerCount >= slotCount)
        : (map.maxPlayerCount === slotCount);

    return (map.gameMode === match.gameMode) && matchModeFitted && playerCountFitted;
}

/**
 * Returns a random item of the array, or undefined if it is empty.
 */
function pickRandom(array) {
    return array[Math.floor(Math.random() * array.length)];
}

/**
 * Returns the name of a random hero of the faction, or an empty name if it has none.
 */
export function pickRandomHeroName(faction) {
    const hero = pickRandom(faction.heroes);

    return (hero === undefined) ? "" : hero.name;
}

/**
 * Returns a random faction which has heroes, and one of its heroes.
 */
function pickRandomLoadout(content) {
    const faction = pickRandom(content.factions.filter((candidate) => candidate.heroes.length > 0));

    return {
        factionName: faction.name,
        heroName: pickRandomHeroName(faction),
    };
}

/**
 * Creates the preset a new tab starts with: 1v1 in Annihilation (or the first game mode if there is none),
 * two players with random loadouts, and a random compatible map.
 */
export function createDefaultMatch(content) {
    const gameMode = content.gameModes.find((candidate) => candidate.name === DEFAULT_GAME_MODE) ?? content.gameModes[0];
    const match = {
        title: "1v1 친선전",
        matchMode: MatchMode.OneOnOne,
        gameMode: (gameMode === undefined) ? "" : gameMode.name,
        mapName: "",
        usingScoreBoard: true,
        players: [],
        teams: [],
    };

    applyMatchMode(match, MatchMode.OneOnOne);
    match.teams[0].color = { r: 1, g: 0, b: 0, a: 1 };
    match.teams[1].color = { r: 0, g: 0, b: 1, a: 1 };
    addPlayer(match, 0, 0, content, "Player 1");
    addPlayer(match, 1, 0, content, "Player 2");

    const map = pickRandom(content.maps.filter((candidate) => isMapCompatible(candidate, match)));
    match.mapName = (map === undefined) ? "" : map.name;

    return match;
}

/**
 * Applies the match mode: the team count and the team size it fixes. Players in removed slots are removed.
 */
export function applyMatchMode(match, mode) {
    const config = getMatchConfig(mode);
    match.matchMode = mode;

    if (config.teamCount >= 0)
        setTeamCount(match, config.teamCount);

    if (config.teamSize >= 0) {
        for (let teamIndex = 0; teamIndex < match.teams.length; teamIndex++)
            setTeamSize(match, teamIndex, config.teamSize);
    }

    return;
}

/**
 * Adds or removes teams at the end until the match has the given number of teams.
 */
function setTeamCount(match, teamCount) {
    while (match.teams.length > teamCount)
        removeTeam(match, match.teams.length - 1);

    while (match.teams.length < teamCount)
        addTeam(match);

    return;
}

/**
 * Adds a white team with one empty slot.
 */
export function addTeam(match) {
    match.teams.push({
        name: "",
        color: { r: 1, g: 1, b: 1, a: 1 },
        score: 0,
        playerIndices: [EMPTY_SLOT],
    });

    return;
}

/**
 * Returns the map's default match mode (its defaultMatchMode, e.g. "2v2", in any letter case).
 * A map without a known one gets the team mode of exactly its players, otherwise FFA (e.g. 5 players), as the map data editor does.
 */
export function getMapMatchMode(map) {
    const named = MATCH_CONFIGS.find((config) => config.label.toLowerCase() === (map.defaultMatchMode ?? "").toLowerCase());
    if (named !== undefined)
        return named.mode;

    const teamModeOfPlayers = MATCH_CONFIGS.find((config) => (config.teamCount === 2) && (config.teamCount * config.teamSize === map.maxPlayerCount));

    return (teamModeOfPlayers === undefined) ? MatchMode.FreeForAll : teamModeOfPlayers.mode;
}

/**
 * Removes the team and its players. Players of the following teams keep pointing to their team.
 */
export function removeTeam(match, teamIndex) {
    for (const playerIndex of match.teams[teamIndex].playerIndices.filter((index) => index !== EMPTY_SLOT))
        removePlayer(match, playerIndex);

    match.teams.splice(teamIndex, 1);

    for (const player of match.players) {
        if ((player !== null) && (player.teamIndex > teamIndex))
            player.teamIndex--;
    }

    return;
}

/**
 * Resizes the team's slots. Players in removed slots are removed.
 */
export function setTeamSize(match, teamIndex, size) {
    const team = match.teams[teamIndex];
    for (const playerIndex of team.playerIndices.slice(size).filter((index) => index !== EMPTY_SLOT))
        removePlayer(match, playerIndex);

    team.playerIndices.splice(size);
    while (team.playerIndices.length < size)
        team.playerIndices.push(EMPTY_SLOT);

    return;
}

/**
 * Creates a player with a random loadout in the empty slot. Reuses a removed player's index if any.
 */
export function addPlayer(match, teamIndex, slotIndex, content, name = "Player") {
    let playerIndex = match.players.indexOf(null);
    if (playerIndex === -1) {
        playerIndex = match.players.length;
        match.players.push(null);
    }

    const loadout = pickRandomLoadout(content);
    match.players[playerIndex] = {
        playerIndex: playerIndex,
        teamIndex: teamIndex,
        name: name,
        factionName: loadout.factionName,
        heroName: loadout.heroName,
        color: "",
        startPosition: NO_START_POSITION,
    };
    match.teams[teamIndex].playerIndices[slotIndex] = playerIndex;
    assignDefaultColors(match);
    assignDefaultStartPositions(match, content);

    return playerIndex;
}

/**
 * Removes the player: its slot becomes empty, and trailing removed players are dropped from the list.
 */
export function removePlayer(match, playerIndex) {
    const team = match.teams[match.players[playerIndex].teamIndex];
    team.playerIndices[team.playerIndices.indexOf(playerIndex)] = EMPTY_SLOT;
    match.players[playerIndex] = null;

    while ((match.players.length > 0) && (match.players[match.players.length - 1] === null))
        match.players.pop();

    return;
}

/**
 * Swaps the contents of two slots, `{ teamIndex, slotIndex }`. Either slot may be empty.
 */
export function swapSlots(match, source, target) {
    const sourceSlots = match.teams[source.teamIndex].playerIndices;
    const targetSlots = match.teams[target.teamIndex].playerIndices;
    const sourcePlayerIndex = sourceSlots[source.slotIndex];
    const targetPlayerIndex = targetSlots[target.slotIndex];

    sourceSlots[source.slotIndex] = targetPlayerIndex;
    targetSlots[target.slotIndex] = sourcePlayerIndex;

    if (sourcePlayerIndex !== EMPTY_SLOT)
        match.players[sourcePlayerIndex].teamIndex = target.teamIndex;

    if (targetPlayerIndex !== EMPTY_SLOT)
        match.players[targetPlayerIndex].teamIndex = source.teamIndex;

    return;
}

/**
 * Removes the empty slots of every team, before the match starts.
 */
export function trimEmptySlots(match) {
    for (const team of match.teams)
        team.playerIndices = team.playerIndices.filter((index) => index !== EMPTY_SLOT);

    return;
}

/**
 * Returns the names of the players in the match.
 */
export function getPlayerNames(match) {
    return match.players
        .filter((player) => player !== null)
        .map((player) => player.name);
}

/**
 * Gives the players without a colour (a new player, or one saved before colours) their colour by the default rule (see getPlayerColors).
 * Once given, the colour is the player's: it changes only when another one is picked, not when the other players' change.
 */
export function assignDefaultColors(match) {
    for (const [playerIndex, color] of getPlayerColors(match))
        match.players[playerIndex].color = color.key;

    return;
}

/**
 * Returns the colour of every player in a slot, by player index. A player's colour is kept; one without a colour gets it by the game's rule:
 * the first player (the first filled slot) is the Player, its teammates take the ally colours and the others the enemy colours,
 * in team and slot order, each the first one not taken yet (by its value: Ally 5 is the Player's). When the side's colours are taken,
 * any free colour; when every colour is taken, the side's first one.
 */
export function getPlayerColors(match) {
    const slottedPlayers = match.teams
        .flatMap((team) => team.playerIndices)
        .filter((index) => index !== EMPTY_SLOT)
        .map((index) => match.players[index]);
    const pickedPlayers = slottedPlayers.filter((player) => player.color !== "");
    const colors = new Map(pickedPlayers.map((player) => [player.playerIndex, PLAYER_COLORS.find((color) => color.key === player.color)]));

    const firstPlayer = slottedPlayers[0];
    for (const player of slottedPlayers.filter((candidate) => candidate.color === "")) {
        const side = (player === firstPlayer)
            ? "player"
            : (player.teamIndex === firstPlayer.teamIndex) ? "ally" : "enemy";
        const sideColors = PLAYER_COLORS.filter((color) => color.key.startsWith(side));
        const takenHexes = new Set([...colors.values()].map((color) => color.hex));
        const isFree = (color) => !takenHexes.has(color.hex);
        colors.set(player.playerIndex, sideColors.find(isFree) ?? PLAYER_COLORS.find(isFree) ?? sideColors[0]);
    }

    return colors;
}

/**
 * Gives the player the colour. The player who has it (by its value: Ally 5 is the Player's) takes the player's colour in exchange.
 */
export function pickColor(match, player, colorKey) {
    const hexOf = (key) => PLAYER_COLORS.find((color) => color.key === key).hex;
    exchangePlayerValue(match, player, "color", colorKey, (a, b) => hexOf(a) === hexOf(b));

    return;
}

/**
 * Returns the number of start positions to pick from: the map's start points, or the match's slots while no known map is selected.
 */
export function getStartPositionCount(match, content) {
    const map = content.maps.find((candidate) => candidate.name === match.mapName);

    return (map === undefined) ? getSlotCount(match) : map.startPoints.length;
}

/**
 * Gives the players without a start position their default one: a new player, or one saved before start positions
 * (or beyond its map's start points). The default is the slot's place in the match: the slots of the teams
 * before it, filled or not, then its slot. So a team starts after the previous team's slots (e.g. 2v2: team 2 starts at C, even
 * while team 1 has no player). If it is taken, the first free one; none left, no start position.
 */
export function assignDefaultStartPositions(match, content) {
    const positionCount = getStartPositionCount(match, content);
    const slots = match.teams.flatMap((team) => team.playerIndices); // A slot's place in the match is its index here.
    const hasPosition = (player) => (player.startPosition !== NO_START_POSITION) && (player.startPosition < positionCount);
    const slottedPlayers = slots.filter((index) => index !== EMPTY_SLOT).map((index) => match.players[index]);
    const takenPositions = new Set(slottedPlayers.filter(hasPosition).map((player) => player.startPosition));

    for (const [slotPlace, playerIndex] of slots.entries()) {
        if ((playerIndex === EMPTY_SLOT) || (hasPosition(match.players[playerIndex])))
            continue;

        const freePositions = [...Array(positionCount).keys()].filter((position) => !takenPositions.has(position));
        const position = (freePositions.includes(slotPlace))
            ? slotPlace
            : (freePositions[0] ?? NO_START_POSITION);
        match.players[playerIndex].startPosition = position;
        takenPositions.add(position);
    }

    return;
}

/**
 * Gives every player its default start position again (see assignDefaultStartPositions): for a new team layout (a new match mode),
 * or a new map (its own start points).
 */
export function resetStartPositions(match, content) {
    for (const player of match.players.filter((candidate) => candidate !== null))
        player.startPosition = NO_START_POSITION;

    assignDefaultStartPositions(match, content);

    return;
}

/**
 * Gives the player the start position. The player who has it takes the player's position in exchange.
 */
export function pickStartPosition(match, player, position) {
    exchangePlayerValue(match, player, "startPosition", position, (a, b) => a === b);

    return;
}

/**
 * Sets the player's field to the value. The other player whose value is the same (see isSame) takes the player's value in exchange.
 */
function exchangePlayerValue(match, player, field, value, isSame) {
    const holder = match.players.find((other) => (other !== null) && (other !== player) && isSame(other[field], value));
    if (holder !== undefined)
        holder[field] = player[field];

    player[field] = value;

    return;
}

/**
 * Checks whether the match can start. Returns the error message, or null if it is valid.
 */
export function validate(match, content) {
    for (const [teamIndex, team] of match.teams.entries()) {
        const playerIndices = team.playerIndices.filter((index) => index !== EMPTY_SLOT);
        if (playerIndices.length === 0)
            return `'팀${teamIndex + 1}'에 플레이어가 존재하지 않습니다.`;

        for (const playerIndex of playerIndices) {
            const player = match.players[playerIndex];
            const slotNumber = team.playerIndices.indexOf(playerIndex) + 1;
            if (player.factionName === "")
                return `'팀${teamIndex + 1}'의 플레이어${slotNumber}의 진영이 선택되지 않았습니다.`;

            if (player.heroName === "")
                return `'팀${teamIndex + 1}'의 플레이어${slotNumber}의 영웅이 선택되지 않았습니다.`;

            if (player.name.trim() === "")
                return `'팀${teamIndex + 1}'의 플레이어${slotNumber}의 이름이 설정되지 않았습니다.`;
        }
    }

    const playerNames = getPlayerNames(match).map((name) => name.trim());
    if (new Set(playerNames).size !== playerNames.length)
        return "플레이어의 이름은 중복될 수 없습니다.";

    if (match.teams.length < 2)
        return "최소한 둘 이상의 팀이 필요합니다.";

    const map = content.maps.find((candidate) => candidate.name === match.mapName);
    if (map === undefined)
        return "맵이 선택되지 않았습니다.";

    if (!isMapCompatible(map, match))
        return "선택한 맵은 현재 게임 모드/설정과 호환되지 않습니다.\n다른 맵을 선택해주세요.";

    return null;
}
