using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using KingArt.BattleLib.Actors;
using KingArt.BattleLib.Public.Upgrades;
using KingArt.BattleLib.Systems;
using KingArt.UI.DataBindingItems.InGameHud;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// Reads what changes during the match: the players' units and buildings, and the strategic points' states.
/// The fog of war is not considered: everything is read.
/// </summary>
public static class GameEntityReader
{
    private const string HeroIdentifierPart = "uniq"; // Of the unique units, the heroes (e.g. unit_ork_warbossuniq_default).

    private const float PointRadius = 8.0f; // In the world. A building this near a strategic point's centre is on it (e.g. a listening post).

    // A listening post's identifier, of any faction, with its tier's number (e.g. bdg_ork_listeningpost_s1: an Ork one of tier 1).
    private static readonly Regex listeningPostPattern = new Regex(@"listeningpost_s(\d)");

    // An upgrade to the next tier (e.g. upg_ork_listeningpost_upgrade1: to tier 2).
    private static readonly Regex tierUpgradePattern = new Regex(@"listeningpost_upgrade(\d)");

    private static readonly HashSet<string> loggedBuildings = new HashSet<string>();

    private static MiniMapModuleViewModel minimap;
    private static Rect area;

    /// <summary>
    /// Takes the match's minimap, and its area in the world.
    /// </summary>
    public static void Connect(MiniMapModuleViewModel minimap, Rect area)
    {
        GameEntityReader.minimap = minimap;
        GameEntityReader.area = area;

        return;
    }

    /// <summary>
    /// Reads the players' units and buildings, and the states of the map's strategic points. Null when no battle is running.
    /// </summary>
    public static LiveState Read(MapData map)
    {
        if (GameMatchReader.FindBattle() == IntPtr.Zero)
            return null;

        var state = new LiveState
        {
            Points = new PointState[map.StrategicPoints.Count],
        };
        for (var i = 0; i < state.Points.Length; i++)
            ReadPoint(ref state.Points[i], map.StrategicPoints[i].EntityId);

        ReadBuildings(state, map);
        ReadUnits(state.Entities);
        state.Entities = state.Entities.OrderBy(entity => entity.Type).ToList();

        return state;
    }

    /// <summary>
    /// Reads the point's state from an entity on it: the point itself, or a building which has taken its place.
    /// </summary>
    private static void ReadPoint(ref PointState point, int entityId)
    {
        if (minimap.EntityService.TryGetEntityInfoActor(entityId, out var entity) && IsPlayer((int)entity.BattleSlotId))
            point.OwnerSlotId = (int)entity.BattleSlotId;

        var conquering = GameMatchReader.Game.BattleView.ConquerSystemActor;
        if (!conquering.IsConquerable(entityId, out var actorId))
            return;

        var conquerable = conquering.GetConquerableActor(actorId);
        if (conquerable.IsBeingConquered)
        {
            point.BeingCaptured = true;
            point.CapturerSlotId = (int)conquerable.ProgressBattleSlotId;
            point.Progress = conquerable.Progress;
        }

        return;
    }

    /// <summary>
    /// Reads the buildings, from when their construction has begun. One on a strategic point belongs to the point's state.
    /// </summary>
    private static void ReadBuildings(LiveState state, MapData map)
    {
        var structures = GameMatchReader.Game.BattleView.StructureSystemActor;
        foreach (var pair in structures._entityIdToStructureActorId)
        {
            var structure = structures.GetStructureActor(pair.Value);
            var phase = structure.CurrentPhase;
            if (phase < StructurePhase.ConstructionSite || !minimap.SpatialService.TryGetPosition2D(pair.Key, out var worldPosition))
                continue;

            var position = GameMapReader.Normalize(worldPosition, area);
            var pointIndex = map.StrategicPoints.FindIndex(point => Vector2.Distance(point.Position, position) < PointRadius / area.width);
            if (pointIndex >= 0)
            {
                ReadPoint(ref state.Points[pointIndex], pair.Key);
                state.Points[pointIndex].Tier = Math.Max(state.Points[pointIndex].Tier, ReadTier(structure, pair.Key));
                LogBuilding(structure, pair.Key);
            }
            else
            {
                AddEntity(state.Entities, pair.Key, _ => MapEntityType.Building, phase == StructurePhase.ConstructionSite);
            }
        }

        return;
    }

    /// <summary>
    /// Returns the tier of the listening post, or 0 if it is not finished or the building is not one.
    /// </summary>
    private static int ReadTier(StructureActor structure, int entityId)
    {
        var match = listeningPostPattern.Match(structure.Identifier);
        if (!match.Success || structure.CurrentPhase < StructurePhase.FinishedStructure)
            return 0;

        var tier = int.Parse(match.Groups[1].Value);
        if (!GameMatchReader.Game.BattleView.UpgradeSystemActor.TryGetUpgradeOptionsActor(entityId, out var upgrades))
            return tier;

        foreach (var slot in upgrades._upgradeSlotDictionary)
        {
            var upgrade = tierUpgradePattern.Match(slot.Value.SlottedUpgrade ?? "");
            if (upgrade.Success && slot.Value.SlotState == UpgradeSlotState.Installed)
                tier = Math.Max(tier, int.Parse(upgrade.Groups[1].Value) + 1);
        }

        return tier;
    }

    /// <summary>
    /// Logs the building on a strategic point with its upgrades, once each: tells how the game names its tiers.
    /// </summary>
    private static void LogBuilding(StructureActor structure, int entityId)
    {
        var description = $"{structure.Identifier}, {structure.CurrentPhase}";
        if (GameMatchReader.Game.BattleView.UpgradeSystemActor.TryGetUpgradeOptionsActor(entityId, out var upgrades))
        {
            foreach (var slot in upgrades._upgradeSlotDictionary)
                description += $", [{slot.Value.SlotTag}: {slot.Value.SlottedUpgrade} {slot.Value.SlotState}]";
        }

        if (loggedBuildings.Add(description))
            Plugin.Logger.LogInfo($"On a point: {description}");

        return;
    }

    /// <summary>
    /// Reads the units on the map.
    /// </summary>
    private static void ReadUnits(List<MapEntity> entities)
    {
        var units = GameMatchReader.Game.BattleView.UnitSystemActor;
        var entityIds = units.GetAllUnitEntityIDs();
        for (var i = 0; i < entityIds.Count; i++)
        {
            var entityId = entityIds[i];
            if (units.IsUnit(entityId, out var actorId) && !units.GetUnitActor(actorId).IsInReserve)
                AddEntity(entities, entityId, GetUnitType, false);
        }

        return;
    }

    /// <summary>
    /// Returns the unit's kind by its identifier.
    /// </summary>
    private static MapEntityType GetUnitType(string identifier) => (identifier.Contains(HeroIdentifierPart))
        ? MapEntityType.Hero
        : MapEntityType.Unit;

    /// <summary>
    /// Returns whether the battle slot is a player's.
    /// </summary>
    private static bool IsPlayer(int slotId) => (MatchDataManager.MatchData?.FindPlayer(slotId) != null);

    /// <summary>
    /// Adds the entity. Nothing when it is not a player's, or not anywhere.
    /// </summary>
    private static void AddEntity(List<MapEntity> entities, int entityId, Func<string, MapEntityType> getType, bool underConstruction)
    {
        if (!minimap.EntityService.TryGetEntityInfoActor(entityId, out var entity))
            return;

        var slotId = (int)entity.BattleSlotId;
        if (!IsPlayer(slotId) || !minimap.SpatialService.TryGetPosition2D(entityId, out var position))
            return;

        entities.Add(new MapEntity
        {
            Type = getType(entity.Identifier),
            SlotId = slotId,
            Position = GameMapReader.Normalize(position, area),
            UnderConstruction = underConstruction,
        });

        return;
    }
}
