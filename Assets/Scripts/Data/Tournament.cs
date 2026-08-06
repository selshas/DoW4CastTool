using System;
using System.Collections.Generic;
using System.Linq;
using Debug = UnityEngine.Debug;
public class Tournament
{
    public class Entry
    {
        public int Score = 0;
        public List<int> PlayerIndices;
        public bool IsAlive = true;
        
        public Entry()
        { }

        public Entry(int teamSize)
        {
            PlayerIndices = new List<int>(new int[teamSize]);
        }

        public Entry(Entry original)
        {
            Score = original.Score;
            PlayerIndices = new List<int>(original.PlayerIndices);
            IsAlive = original.IsAlive;
        }

        public Entry Clone()
            => new Entry(this);
    }

    public class Group
    {
        public int Id;
        public string Title;

        public byte TeamSize;

        public byte TargetScore; // first to N

        public byte InitialEntryCount;

        public BinaryTree<Entry> Matchups;

        public List<MatchPlayer> Players;

        public TournamentLoadoutRule LoadoutRule = TournamentLoadoutRule.Free;

        public bool IsOngoing = false;

        public List<Entry> InitialEntries;

        public Group()
        {
        }

        public Group(int id, string title, byte teamSize, byte entryCount, byte targetScore, TournamentLoadoutRule loadoutRule)
        {
            Id = id;
            Title = title;
            TeamSize = teamSize;
            TargetScore = targetScore;
            InitialEntryCount = entryCount;

            Players = new List<MatchPlayer>(InitialEntryCount * TeamSize);
            Matchups = BuildMatchBracket();

            LoadoutRule = loadoutRule;

            CreateEntries();

            return;
        }

        public BinaryTree<Entry> BuildMatchBracket()
            => new BinaryTree<Entry>(null, BinaryTreeInitOption.TargetLeafCount, InitialEntryCount);

        /// <summary>
        /// Populates the first matches. They would be the start line.
        /// </summary>
        public void CreateEntries()
        {
            if (IsOngoing)
                throw new InvalidOperationException("The group already have started the match can not be modified.");

            for (var i = 0; i < InitialEntryCount * TeamSize; i++)
            {
                var playerData = new MatchPlayer();
                playerData.FactionName = FactionDataLoader.Instance.GetRandomFactionName();
                playerData.HeroName = FactionDataLoader.Instance.GetRandomHeroName(playerData.FactionName);
                Players.Add(playerData);
            }

            InitialEntries = new List<Entry>(InitialEntryCount);
            var playerIndex = 0;
            for (var i = 0; i < InitialEntryCount; i++)
            {
                var entryData = new Entry(TeamSize);
                for (var j = 0; j < entryData.PlayerIndices.Count; j++)
                {
                    entryData.PlayerIndices[j] = playerIndex;
                    playerIndex++;
                }

                InitialEntries.Add(entryData);
            }

            ReassignInitialEntries();

            return;
        }

        public void TrimEntries()
        {
            var diff = InitialEntryCount - InitialEntries.Count;
            if (diff == 0)
                return;

            if (diff > 0)
            {
                for (var i = 0; i < diff; i++)
                    InitialEntries.Add(new Entry(TeamSize));
            }
            else
            {
                InitialEntries = InitialEntries.GetRange(0, InitialEntryCount);
            }

            return;
        }

        public void ReassignInitialEntries()
        {
            if (IsOngoing)
                throw new InvalidOperationException("Can not reassign initial entries for ongoing tournament.");

            // While 'Matchups.LeafNodes.Length' is next power of 2, but the entry count may not equal to 'Matchups.LeafNodes.Length'
            // By distributing bye entries, iteration_1 can have power of 2 entries.

            var pairedMatchCount = (InitialEntryCount < Matchups.LeafNodes.Length)
                ? (Matchups.LeafNodes.Length / 2)
                : (InitialEntryCount / 2);

            var queue = new Queue<int>();
            var firstEntries = Matchups.LeafNodes;
            for (var i = 0; i < InitialEntryCount; i++)
            {
                var index = (i < pairedMatchCount) ? (i * 2) : ((i - pairedMatchCount) * 2 + 1);
                queue.Enqueue(index);
            }
            for (var entryIndex = 0; entryIndex < InitialEntryCount && queue.TryDequeue(out var index); entryIndex++)
            {
                firstEntries[index].Value = InitialEntries[entryIndex];
            }

            return;
        }

        public void ResizeTeam(byte targetTeamSize)
        {
            if (IsOngoing)
                throw new InvalidOperationException("The group already have started the match can not be modified.");

            var teamSizeDelta = (targetTeamSize - TeamSize);
            if (teamSizeDelta == 0)
                return;

            if (teamSizeDelta < 0)
            {
                var newPlayerSet = new List<MatchPlayer>(InitialEntryCount * targetTeamSize);
                foreach (var entry in Matchups.LeafNodes.Select(x => x.Value))
                {
                    if (entry == default)
                        continue;

                    for (var i = 0; i < targetTeamSize; i++)
                    {
                        if (i >= targetTeamSize)
                            continue;

                        var playerIndex = entry.PlayerIndices[i];
                        var playerData = Players[playerIndex];

                        newPlayerSet.Add(playerData);
                    }
                    entry.PlayerIndices.RemoveRange(targetTeamSize, entry.PlayerIndices.Count - targetTeamSize);
                }

                Players = newPlayerSet;
            }
            else
            {
                foreach (var entry in Matchups.LeafNodes.Select(x => x.Value))
                {
                    if (entry == default)
                        continue;

                    for (var i = 0; i < teamSizeDelta; i++)
                        entry.PlayerIndices.Add(-1);
                }
            }

            TeamSize = targetTeamSize;

            return;
        }

        public void Win(int nodeIndex)
        {
            var node = Matchups.GetNode(nodeIndex);
            var parent = Matchups.GetNode(node.ParentIndex);
            var entryData = node.Value.Clone();
            entryData.Score++;

            parent.Value = entryData;

            IsOngoing = true;

            if (parent.LeftIndex == nodeIndex)
                Lose(parent.RightIndex);
            else
                Lose(parent.LeftIndex);
            
            return;
        }

        public void Lose(int nodeIndex)
        {
            var stack = new Stack<int>();
            stack.Push(nodeIndex);
            while (stack.Count > 0)
            {
                nodeIndex = stack.Pop();
                var node = Matchups.GetNode(nodeIndex);
                
                if (node.LeftIndex != -1)
                    stack.Push(node.LeftIndex);

                if (node.RightIndex != -1)
                    stack.Push(node.RightIndex);

                if (node.Value == default)
                    continue;

                node.Value.IsAlive = false;
            }

            return;
        }

    } // Group

}