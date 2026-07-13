using System;
using UnityEngine;

public enum BinaryTreeInitOption
{
    None,
    TargetDepth,
    TargetLeafCount,
}

public class BinaryTree<T>
{
    public class Node
    {
        public int Index { get; private set; } = -1;
        
        public int ParentIndex 
            => (Index - 1) / 2;
        
        public int LeftIndex 
            => IsLeaf ? -1 : Index * 2 + 1;
        public int RightIndex
            => IsLeaf ? - 1 : Index * 2 + 2;
        
        public bool IsLeaf { get; private set; }

        public int Depth
        {
            get
            {
                var n = Index + 1;
                var depth = 0;
                while (n > 1)
                { 
                    n >>= 1;
                    depth++;
                }

                return depth;
            }
        }

        public T Value;

        private Node()
        { }

        public Node(int index, bool isLeaf, T defaultValue = default)
        {
            Index = index;
            Value = defaultValue;
            IsLeaf = isLeaf;
        }
    }

    public Node[] nodes;

    public Node[] LeafNodes
        => GetLeafNodes();

    public Node RootNode
        => nodes[0];

    public int Depth { get; private set; }
    public int NodeCount 
        => nodes.Length;

    public static int GetNodeIndexStartsAtDepth(int depth)
        => (1 << depth) - 1;

    public BinaryTree()
    { }

    public BinaryTree(T defaultValue, BinaryTreeInitOption option, int optionValue)
    {
        var nodeCount = 0;
        var targetDepth = 0;

        switch (option)
        {
            case BinaryTreeInitOption.TargetDepth:
                {
                    targetDepth = optionValue;
                    nodeCount = (1 << (targetDepth + 1)) - 1;

                    break;
                }

            case BinaryTreeInitOption.TargetLeafCount:
                {
                    var leafCount_target = optionValue;
                    var leafCount = Mathf.NextPowerOfTwo(leafCount_target);

                    nodeCount = (leafCount * 2 - 1);

                    targetDepth = 0;
                    var branchCount = leafCount;
                    while (branchCount > 1)
                    {
                        targetDepth++;
                        branchCount = (branchCount >> 1);
                    }

                    break;
                }

            default:
                break;
        }

        var nodes = new Node[nodeCount];
        for (var depth = 0; depth <= targetDepth; depth++)
        {
            var index_start = GetNodeIndexStartsAtDepth(depth);
            var index_start_next = GetNodeIndexStartsAtDepth(depth + 1);

            var areLeaves = (depth == targetDepth);
            var childNodeCount = (index_start_next - index_start);
            for (var i = 0; i < childNodeCount; i++)
            {
                var index = index_start + i;
                nodes[index] = new Node(index, areLeaves, defaultValue);
            }
        }

        this.nodes = nodes;
        Depth = targetDepth;
    }

    /// <summary>
    /// Get all leafNodes
    /// </summary>
    public Node[] GetLeafNodes()
        => GetNodesByDepth(Depth);

    public Node[] GetNodesByDepth(int depth)
    {
        var i = GetNodeIndexStartsAtDepth(depth);
        var j = GetNodeIndexStartsAtDepth(depth + 1);

        return new Span<Node>(nodes, i, j - i).ToArray();
    }

    /// <summary>
    /// Get a node by depth and the index along the depth
    /// </summary>
    public Node GetNodeByDepth(int depth, int index)
    {
        var i = GetNodeIndexStartsAtDepth(depth) + index;
        return nodes[i];
    }

    /// <summary>
    /// Get a node by its unique index.
    /// </summary>
    public Node GetNode(int index)
        => nodes[index];

    public Node GetParent(Node parent)
        => nodes[parent.ParentIndex];
    public Node GetParent(int parentIndex)
        => nodes[nodes[parentIndex].ParentIndex];

    public Node GetLeft(Node parent)
        => nodes[parent.LeftIndex];
    public Node GetLeft(int parentIndex)
        => nodes[nodes[parentIndex].LeftIndex];

    public Node GetRight(Node parent)
        => nodes[parent.RightIndex];
    public Node GetRight(int parentIndex)
        => nodes[nodes[parentIndex].RightIndex];
}
