using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

[AddComponentMenu("OutputApp/TournementManager/TournamentGroupView")]
public class TournamentGroupView : SingletonBehaviour<TournamentGroupView>
{
    public Button Button_Modify;
    public Button Button_Delete;

    [HideInInspector] public int GroupId;

    public int EntryMinVerticalSpacing = 32;
    public int EntryMaxVerticalSpacing = 300;
    public int IterationSpacing = 150;
    public int Padding_Horizontal = 64;
    public int Padding_Vertical = 48;

    [SerializeField] private RectTransform iterationContainer;
    [SerializeField] private RectTransform lineContainer;
    [SerializeField] private RectTransform cardContainer;
    [SerializeField] private GameObject TournamentEntrySlotPrefab;
    [SerializeField] private GameObject TournamentEntryCardPrefab;

    private GameObjectPool tournamentEntrySlotPool;
    private GameObjectPool tournamentEntryCardPool;
    private GameObjectPool bracketLinePool;

    private ScrollRect scrollRect;

    protected override void OnInitialize()
    {
        Button_Modify.onClick.AddListener(() =>
        {
            var groupData = GetCurrentGroupData();

            var editor = PopupManager.Instance.ShowPopup<TournamentGroupEditorPopup>(0);
            editor.Form.SetData(groupData);
        });
        Button_Delete.onClick.AddListener(() =>
        {
            PopupManager.Instance.ShowPopup<PopupWindow>(0, new PopupConfiguration()
            {
                Buttons = {
                    new PopupConfiguration.Button()
                    {
                        Label = "Confirm",
                        Color = Color.red,
                        onClick = (popup) =>
                        {
                            TournamentManager.Instance.DeleteExistingGroup(GroupId);
                        },
                    },
                    new PopupConfiguration.Button()
                    {
                        Label = "Cancel",
                        Color = Color.grey,
                    },
                }
            });
        });

        scrollRect = GetComponent<ScrollRect>();

        tournamentEntrySlotPool = GameObjectPool.Create(
            "TournamentEntrySlot",
            createFunc: () =>
            {
                return Instantiate(TournamentEntrySlotPrefab);
            }, 
            actionOnGet: (instance) => 
            {
            },
            actionOnRelease: (instance) => 
            {
            },
            actionOnDestroy: (instance) => 
            {
            
            }
        );

        tournamentEntryCardPool = GameObjectPool.Create(
            "TournamentEntryCard",
            createFunc: () =>
            {
                return Instantiate(TournamentEntryCardPrefab);
            },
            actionOnGet: (instance) =>
            {
            },
            actionOnRelease: (instance) =>
            {
            },
            actionOnDestroy: (instance) =>
            {

            }
        );
        var linePrototype = lineContainer.GetChild(0).gameObject;
        bracketLinePool = GameObjectPool.Create(
            "TournamentBracketLinePool",
            createFunc: () =>
            {
                return Instantiate(linePrototype);
            },
            actionOnGet: (instance) =>
            {
            },
            actionOnRelease: (instance) =>
            {
            },
            actionOnDestroy: (instance) =>
            {

            }
        );

        return;
    }

    public void LoadData(int groupId)
    {
        GroupId = groupId;
        RebuildLayout();

        return;
    }

    public void SaveData()
    {
        var groupData = TournamentDataLoader.Instance.Groups[GroupId];
        TournamentDataLoader.Instance.SaveGroup(groupData);

        return;
    }

    public Tournament.Group GetCurrentGroupData()
        => TournamentDataLoader.Instance.Groups[GroupId];

    public void RebuildLayout()
    {
        ClearLayout();
        Debug.Log($"[{nameof(TournamentGroupView)}] Building Layout");


        var iterationContianerLayoutElement = iterationContainer.GetComponent<LayoutElement>();

        var scrollContentTransform = scrollRect.content;
        var scrollContentLaytoutElement = scrollContentTransform.GetComponent<LayoutElement>();

        var groupData = TournamentDataLoader.Instance.Groups[GroupId];
        var teamSize = groupData.TeamSize;

        var iterations = new BinaryTree<Tournament.Entry>.Node[groupData.Matchups.Depth + 1][];
        for (var i = 0; i <= groupData.Matchups.Depth; i++)
        {
            var depth = groupData.Matchups.Depth - i;
            var nodes = groupData.Matchups.GetNodesByDepth(depth);
            iterations[i] = nodes;
        }

        var slotWidth = 0.0f;
        var slotHeight = 0.0f;

        var entrySlotTransforms = new RectTransform[groupData.Matchups.NodeCount];
        var iterationX = (float)Padding_Horizontal;
        var iterationColumns = new UIItemList<BinaryTree<Tournament.Entry>.Node[]>(iterationContainer, iterations, (child, nodes, iteration) => 
        {
            var entrySlotContainer = child;
            entrySlotContainer.Clear();

            var entrySlotContainerRectTransform = entrySlotContainer.GetComponent<RectTransform>();

            var iterationWidth = 0.0f;
            for (var i = 0; i < nodes.Length; i++)
            {
                var node = nodes[i];
                var entrySlotObj = tournamentEntrySlotPool.Get(entrySlotContainer, false); // Pull from the pool.
                var rectTransform = entrySlotObj.GetComponent<RectTransform>();
                var entrySlot = entrySlotObj.GetComponent<TournamentEntrySlot>();

                entrySlot.SetNodeIndex(node.Index);
                entrySlot.SetSlotCount(teamSize);

                var entryData = node.Value;
                var isLeafNode = (node.Depth == groupData.Matchups.Depth);
                var isContributingToHeight = (entryData != null || !isLeafNode);
                if (isContributingToHeight)
                    iterationWidth = Mathf.Max(rectTransform.rect.width, iterationWidth);

                entrySlotObj.SetActive(isContributingToHeight);

                slotWidth = Mathf.Max(slotWidth, rectTransform.rect.width);
                slotHeight = Mathf.Max(slotHeight, rectTransform.rect.height);

                entrySlotTransforms[node.Index] = rectTransform;
            }

            var iterationPos = entrySlotContainerRectTransform.anchoredPosition;
            iterationPos.x = iterationX;
            entrySlotContainerRectTransform.anchoredPosition = iterationPos;

            iterationX += iterationWidth;
            if (iteration < (iterations.Length - 1))
                iterationX += IterationSpacing;
        });

        var preferredWidth = iterationX + Padding_Horizontal;
        var availableWidth = scrollRect.viewport.rect.width - (Padding_Horizontal * 2);
        var isHorizontalScrollOn = (preferredWidth > scrollRect.viewport.rect.width);
        var scrollHeight = (isHorizontalScrollOn)
            ? scrollRect.horizontalScrollbar.GetComponent<RectTransform>().rect.height
            : 0;

        var totalSlotHeight = (groupData.InitialEntryCount * slotHeight);
        var verticalSpacingCount = (float)(groupData.InitialEntryCount - 1);
        var totalMinVerticalSpacing = (EntryMinVerticalSpacing * verticalSpacingCount);
        var preferredHeight = totalSlotHeight + totalMinVerticalSpacing + (Padding_Vertical * 2);
        var availableHeight = scrollRect.viewport.rect.height - (Padding_Vertical * 2);
        var isVerticalScrollOn = (preferredHeight > scrollRect.viewport.rect.height);
        var scrollWidth = (isVerticalScrollOn)
            ? scrollRect.verticalScrollbar.GetComponent<RectTransform>().rect.width
            : 0;

        var minHeight = scrollRect.viewport.rect.height + scrollHeight;
        var verticalSpacing = (scrollRect.viewport.rect.height < preferredHeight)
            ? EntryMinVerticalSpacing
            : Mathf.Min(EntryMaxVerticalSpacing, (scrollRect.viewport.rect.height - totalSlotHeight - (Padding_Vertical * 2)) / verticalSpacingCount);

        var totalPreferredVerticalSpacing = verticalSpacing * verticalSpacingCount;
        preferredHeight = totalSlotHeight + totalPreferredVerticalSpacing + (Padding_Vertical * 2);
        var padding_top = (scrollRect.viewport.rect.height > preferredHeight) ? (scrollRect.viewport.rect.height - preferredHeight) * 0.5f : Padding_Vertical;

        for (var iteration = 0; iteration < iterationColumns.Count; iteration++)
        {
            var column = iterationColumns.GetInstance(iteration);
            var entryNodes = iterationColumns.GetData(iteration);

            // Set Positions
            var k = 0;
            for (var i = 0; i < entryNodes.Length; i++)
            {
                var entryNode = entryNodes[i];
                var rectTransform = entrySlotTransforms[entryNode.Index];
                var entrySlot = rectTransform.GetComponent<TournamentEntrySlot>();

                var node = groupData.Matchups.GetNode(entrySlot.NodeIndex);
                var entryData = node.Value;

                var isLeafNode = (node.Depth == groupData.Matchups.Depth);
                if (isLeafNode)
                {
                    if (entryData != null)
                    {
                        rectTransform.anchoredPosition = new Vector2(
                            rectTransform.rect.width * 0.5f,
                            -(padding_top + Mathf.RoundToInt(slotHeight * 0.5f)) + -Mathf.RoundToInt(slotHeight + verticalSpacing) * k++
                        );
                    }
                }
                else
                {
                    var childTransforms = new List<RectTransform>(2);

                    // bye
                    if (iteration == 1)
                    {
                        var leftNode = groupData.Matchups.GetNode(node.LeftIndex);
                        var rightNode = groupData.Matchups.GetNode(node.RightIndex);

                        if (leftNode.Value != default && rightNode.Value != default)
                        { 
                            childTransforms.Add(entrySlotTransforms[node.LeftIndex]);
                            childTransforms.Add(entrySlotTransforms[node.RightIndex]);
                        }
                        else if (leftNode.Value != default)
                        {
                            childTransforms.Add(entrySlotTransforms[node.LeftIndex]);
                            //node.Value = left.Value;
                        }
                        else if (rightNode.Value != default)
                        {
                            childTransforms.Add(entrySlotTransforms[node.RightIndex]);
                            //node.Value = right.Value;
                        }
                    }
                    else
                    {
                        childTransforms.Add(entrySlotTransforms[node.LeftIndex]);
                        childTransforms.Add(entrySlotTransforms[node.RightIndex]);
                    }

                    var childrenCenterPos = GetCenterPosition(childTransforms.ToArray());

                    rectTransform.position = childrenCenterPos;
                    var slotPos = rectTransform.anchoredPosition;
                    rectTransform.anchoredPosition = new Vector2(slotWidth * 0.5f, slotPos.y);
                }
            }
        }

        preferredHeight += scrollHeight;

        // Recalculate due to change of preferredHeight.
        isVerticalScrollOn = (preferredHeight > scrollRect.viewport.rect.height);
        scrollWidth = (isVerticalScrollOn)
            ? scrollRect.verticalScrollbar.GetComponent<RectTransform>().rect.width
            : 0;

        preferredWidth += scrollWidth;


        iterationContianerLayoutElement.preferredWidth = preferredWidth;
        iterationContianerLayoutElement.preferredHeight = preferredHeight;
        iterationContianerLayoutElement.minHeight = minHeight;
        scrollContentLaytoutElement.preferredWidth = preferredWidth;
        scrollContentLaytoutElement.preferredHeight = preferredHeight;
        scrollContentLaytoutElement.minHeight = minHeight;


        // Attach Line connection
        for (var i = 0; i < entrySlotTransforms.Length; i++)
        {
            var node = groupData.Matchups.GetNode(i);
            if (node.IsLeaf)
                continue;

            var entryData = node.Value;

            var line = bracketLinePool.Get(lineContainer, false);
            line.transform.localPosition = Vector3.zero;
            line.transform.localScale = Vector3.one;

            var mergeStroke_matche = line.GetComponent<MergeStroke>();
            var mergeStroke_winner = line.transform.GetChild(0).GetComponent<MergeStroke>();

            var output = entrySlotTransforms[i];
            mergeStroke_matche.OutputTransform = output;
            mergeStroke_winner.OutputTransform = output;

            var inputA = entrySlotTransforms[node.LeftIndex];
            var inputB = entrySlotTransforms[node.RightIndex];

            if (inputA.gameObject.activeSelf)
            {
                mergeStroke_matche.InputTransform_A = inputA;
                mergeStroke_winner.InputTransform_A = inputA;

                if (entryData != null)
                {
                    var nodeLeft = groupData.Matchups.GetNode(node.LeftIndex);
                    mergeStroke_winner.gameObject.SetActive(nodeLeft.Value == entryData);
                }
            }
            else
            {
                mergeStroke_matche.InputTransform_A = null;
                mergeStroke_winner.InputTransform_A = null;
                mergeStroke_winner.gameObject.SetActive(false);
            }

            if (inputB.gameObject.activeSelf)
            {
                mergeStroke_matche.InputTransform_B = inputB;
                mergeStroke_winner.InputTransform_B = inputB;

                if (entryData != null)
                {
                    var nodeRight = groupData.Matchups.GetNode(node.RightIndex);
                    mergeStroke_winner.gameObject.SetActive(nodeRight.Value == entryData);
                }
            }
            else
            {
                mergeStroke_matche.InputTransform_B = null;
                mergeStroke_winner.InputTransform_B = null;
                mergeStroke_winner.gameObject.SetActive(false);
            }
        }

        // Spawn Entry Cards
        for (int i = 0; i < entrySlotTransforms.Length; i++)
        {
            var node = groupData.Matchups.GetNode(i);
            var entrySlotTransform = entrySlotTransforms[i];

            var entryData = node.Value;
            if (entryData == null)
                continue;

            var cardObject = tournamentEntryCardPool.Get(cardContainer, false);

            var entryCard = cardObject.GetComponent<TournamentEntryCard>();
            entryCard.SetData(entryData);

            var cardTransform = (RectTransform)cardObject.transform;
            cardTransform.position = entrySlotTransform.position;
            cardTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, entrySlotTransform.rect.width);
            cardTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, entrySlotTransform.rect.height);
        }

        return;
    }

    private void ClearLayout()
    { 
        tournamentEntrySlotPool.ReleaseAll();
        tournamentEntryCardPool.ReleaseAll();
        bracketLinePool.ReleaseAll();

        scrollRect.verticalNormalizedPosition = 1;
        scrollRect.horizontalNormalizedPosition = 0;

        return;
    }
    
    public Vector3 GetCenterPosition(RectTransform[] rectTransforms)
    {
        var total = Vector3.zero;
        var num_points = 0;
        var corners = new Vector3[4];
        foreach (var rectTransform in rectTransforms)
        {
            rectTransform.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                total += corner;
                num_points++;
            }
        }

        return total / num_points;
    }

    public bool HasMatchNodeByeEntry(int nodeIndex)
    {
        var groupData = GetCurrentGroupData();
        var parentNode = groupData.Matchups.GetNode(nodeIndex);
        if (parentNode.IsLeaf)
            throw new InvalidOperationException($"Leaf node can not run {nameof(HasMatchNodeByeEntry)}, it doesn't have child nodes.");

        var leftNode = groupData.Matchups.GetNode(parentNode.LeftIndex);
        var rightNode = groupData.Matchups.GetNode(parentNode.RightIndex);

        return (leftNode.Value != default) ^ (rightNode.Value != default);
    }

    public void ReturnToList()
    {
        ClearLayout();

        TournamentGroupList.Instance.gameObject.SetActive(true);
        TournamentGroupView.Instance.gameObject.SetActive(false);

        return;
    }

}