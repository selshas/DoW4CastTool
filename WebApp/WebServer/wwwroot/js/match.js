// Match setup rules and edits, on the data format the overlay reads (MatchData).
// Empty player slots are EMPTY_SLOT in team.playerIndices. Removed players are null in match.players.

export const EMPTY_SLOT = -1;
export const MAX_TEAM_COUNT = 8;
export const MAX_TEAM_SIZE = 4;

// Same flags as the overlay's MatchMode enum.
export const MatchMode = {
    OneOnOne: 0b00001,
    TwoOnTwo: 0b00010,
    ThreeOnThree: 0b00100,
    FourOnFour: 0b01000,
    FreeForAll: 0b10000,
    Free: 0b11111,
};

// Match modes in display order. A teamCount or teamSize of -1 is not fixed by the mode.
export const MATCH_CONFIGS = [
    { mode: MatchMode.OneOnOne, label: "1v1", teamCount: 2, teamSize: 1 },
    { mode: MatchMode.TwoOnTwo, label: "2v2", teamCount: 2, teamSize: 2 },
    { mode: MatchMode.ThreeOnThree, label: "3v3", teamCount: 2, teamSize: 3 },
    { mode: MatchMode.FourOnFour, label: "4v4", teamCount: 2, teamSize: 4 },
    { mode: MatchMode.FreeForAll, label: "FFA", teamCount: -1, teamSize: 1 },
    { mode: MatchMode.Free, label: "Free", teamCount: -1, teamSize: -1 },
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
 * Returns whether the map is played in the match's game mode, and fits its player slots:
 * exactly as many start points in a team match (1v1 ~ 4v4), at least as many in FFA and Free.
 */
export function isMapCompatible(map, match) {
    const slotCount = getSlotCount(match);
    const playerCountFitted = (getMatchConfig(match.matchMode).teamCount === -1)
        ? (map.maxPlayerCount >= slotCount)
        : (map.maxPlayerCount === slotCount);

    return (map.gameMode === match.gameMode) && playerCountFitted;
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
 * Creates the preset a new tab starts with: 1v1 in the first game mode, two players with random loadouts, and a random compatible map.
 */
export function createDefaultMatch(content) {
    const gameMode = content.gameModes[0];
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
    };
    match.teams[teamIndex].playerIndices[slotIndex] = playerIndex;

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
