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
    /// <returns>
    /// Returns null if the given node index is out of range.
    /// </returns>
    public Node GetNode(int nodeIndex)
    {
        if (nodeIndex < 0 || nodeIndex >= nodes.Length)
            return null;
        
        return nodes[nodeIndex];
    }

    /// <summary>
    /// Get the parent node.
    /// </summary>
    /// <returns>
    /// Returns null if the given node is the root.
    /// </returns>
    public Node GetParent(Node node)
    {
        var parentNodeIndex = node.ParentIndex;
        if (parentNodeIndex < 0) // Root node hits
            return null;

        if (parentNodeIndex >= nodes.Length)
            throw new IndexOutOfRangeException("ChildNode's index must not exceed node array.");

        return nodes[parentNodeIndex];
    }

    /// <summary>
    /// Get the parent node.
    /// </summary>
    /// <returns>
    /// Returns null if the given node index is out of range or the root.
    /// </returns>
    public Node GetParent(int nodeIndex)
    {
        if (nodeIndex < 0 || nodeIndex >= nodes.Length)
            return null;

        var parentNodeIndex = nodes[nodeIndex].ParentIndex;
        if (parentNodeIndex < 0 || parentNodeIndex >= nodes.Length)
            return null;

        return nodes[parentNodeIndex];
    }

    /// <summary>
    /// Get the parent node.
    /// </summary>
    /// <returns>
    /// Returns null if the given node index is the leaf.
    /// </returns>
    public Node GetLeft(Node node)
    {
        var nodeIndex = node.LeftIndex;
        if (nodeIndex < 0 || nodeIndex >= nodes.Length)
            return null;

        return nodes[nodeIndex];
    }

    /// <summary>
    /// Get the parent node.
    /// </summary>
    /// <returns>
    /// Returns null if the given node index is out of range or the leaf.
    /// </returns>
    public Node GetLeft(int nodeIndex)
    {
        if (nodeIndex < 0 || nodeIndex >= nodes.Length)
            return null;

        var parentNode = nodes[nodeIndex];
        var childNodeIndex = parentNode.LeftIndex;
        if (childNodeIndex < 0) // Leaf node hits
            return null;

        if (childNodeIndex >= nodes.Length)
            throw new IndexOutOfRangeException("ChildNode's index must not exceed node array.");

        return nodes[childNodeIndex];
    }

    /// <summary>
    /// Get the parent node.
    /// </summary>
    /// <returns>
    /// Returns null if the given node is the leaf.
    /// </returns>
    public Node GetRight(Node node)
    {
        var childNodeIndex = node.RightIndex;
        if (childNodeIndex < 0) // Leaf node hits
            return null;

        if (childNodeIndex >= nodes.Length)
            throw new IndexOutOfRangeException("ChildNode's index must not exceed node array.");

        return nodes[childNodeIndex];
    }

    /// <summary>
    /// Get the parent node.
    /// </summary>
    /// <returns>
    /// Returns null if the given node index is out of range or the leaf.
    /// </returns>
    public Node GetRight(int nodeIndex)
    {
        if (nodeIndex < 0 || nodeIndex >= nodes.Length)
            return null;

        var parentNode = nodes[nodeIndex];
        var childNodeIndex = parentNode.RightIndex;
        if (childNodeIndex < 0) // Leaf node hits
            return null;

        if (childNodeIndex >= nodes.Length)
            throw new IndexOutOfRangeException("ChildNode's index must not exceed node array.");

        return nodes[childNodeIndex];
    }

}