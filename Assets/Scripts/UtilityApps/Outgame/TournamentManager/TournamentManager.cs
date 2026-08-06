using System.Linq;

public class TournamentManager : UtilityAppBase
{
    public static TournamentManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        return;
    }

    public override void InitializeInputs()
    {
    }

    public Tournament.Group CreateNewGroup(string title, byte teamSize, byte entryCount, byte targetScore, TournamentLoadoutRule loadoutRule)
    {
        var groups = TournamentDataLoader.Instance.Groups;
        var groupId = (groups.Keys.Count > 0)
            ? (groups.Keys.OrderByDescending(x => x).First() + 1)
            : 0;

        var groupData = new Tournament.Group(groupId, title, teamSize, entryCount, targetScore, loadoutRule);
        groups.Add(groupId, groupData);

        TournamentDataLoader.Instance.SaveGroup(groupData);

        return groupData;
    }

    public Tournament.Group ModifyExistingGroup(int id, string title, byte teamSize, byte entryCount, TournamentLoadoutRule loadoutRule)
    {
        var groupData = TournamentDataLoader.Instance.Groups[id];
        if (groupData.IsOngoing)
            return groupData;

        // Some code pattern could be wasting here but consistency over micro optimization.

        if (groupData.Title != title)
        {
            groupData.Title = title;
        }

        if (groupData.InitialEntryCount != entryCount)
        {
            groupData.InitialEntryCount = entryCount;
            groupData.Matchups = groupData.BuildMatchBracket();
            groupData.TrimEntries();
            groupData.ReassignInitialEntries();
        }

        if (groupData.TeamSize != teamSize)
        {
            groupData.ResizeTeam(teamSize);
        }

        if (groupData.LoadoutRule != loadoutRule)
        {
            groupData.LoadoutRule = loadoutRule;
        }

        TournamentDataLoader.Instance.SaveGroups();

        return groupData;
    }

    public void DeleteExistingGroup(int id)
    {
        TournamentDataLoader.Instance.DeleteGroup(id);

        return;
    }
}