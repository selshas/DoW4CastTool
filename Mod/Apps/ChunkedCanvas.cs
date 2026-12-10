using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// A drawable canvas of 512x512 tiles, ported from the Overlay project.
/// </summary>
public class ChunkedCanvas
{
    public const int CHUNK_SIZE = 512;

    private RenderTexture[,] chunks;
    private RawImage[,] chunkImages;
    private readonly CommandBuffer clearCommands = new CommandBuffer { name = "ChunkedCanvas.Clear" }; // See Clear.

    // A spot's values go in a property block, drawn with the shared material through a command buffer (see BlitSpot): the material
    // assets are never written, so play sessions leave no changes in them.
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int CursorPosId = Shader.PropertyToID("_CursorPos");
    private static readonly int RadiusId = Shader.PropertyToID("_Radius");
    private static Mesh chunkQuad; // See GetChunkQuad.
    private readonly CommandBuffer spotCommands = new CommandBuffer { name = "ChunkedCanvas.BlitSpot" };
    private readonly MaterialPropertyBlock spotProperties = new MaterialPropertyBlock();

    public int Cols { get; private set; }
    public int Rows { get; private set; }
    public int CanvasWidth { get; private set; }
    public int CanvasHeight { get; private set; }

    public ChunkedCanvas(int width, int height, RectTransform parent)
    {
        CanvasWidth = width;
        CanvasHeight = height;

        Cols = Mathf.CeilToInt((float)width / CHUNK_SIZE);
        Rows = Mathf.CeilToInt((float)height / CHUNK_SIZE);

        chunks = new RenderTexture[Cols, Rows];

        for (int c = 0; c < Cols; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                chunks[c, r] = new RenderTexture(CHUNK_SIZE, CHUNK_SIZE, 0, GraphicsFormat.R8G8B8A8_UNorm, 0)
                {
                    hideFlags = HideFlags.HideAndDontSave, // Kept when the game unloads its unused assets between scenes.
                };
            }
        }

        CreateChunkImages(parent);
        Clear();

        return;
    }

    private RawImage[,] CreateChunkImagesOnParent(RectTransform parent, bool raycastTarget)
    {
        var images = new RawImage[Cols, Rows];

        for (int c = 0; c < Cols; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                float anchorMinX = (float)(c * CHUNK_SIZE) / CanvasWidth;
                float anchorMinY = (float)(r * CHUNK_SIZE) / CanvasHeight;
                float anchorMaxX = (float)Mathf.Min((c + 1) * CHUNK_SIZE, CanvasWidth) / CanvasWidth;
                float anchorMaxY = (float)Mathf.Min((r + 1) * CHUNK_SIZE, CanvasHeight) / CanvasHeight;

                int actualWidth = Mathf.Min(CHUNK_SIZE, CanvasWidth - c * CHUNK_SIZE);
                int actualHeight = Mathf.Min(CHUNK_SIZE, CanvasHeight - r * CHUNK_SIZE);

                var go = new GameObject($"Chunk_{c}_{r}");
                var rt = go.AddComponent<RectTransform>();
                rt.SetParent(parent, false);
                go.layer = parent.gameObject.layer;

                rt.anchorMin = new Vector2(anchorMinX, anchorMinY);
                rt.anchorMax = new Vector2(anchorMaxX, anchorMaxY);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                var img = go.AddComponent<RawImage>();
                img.texture = chunks[c, r];
                img.uvRect = new Rect(0, 0, (float)actualWidth / CHUNK_SIZE, (float)actualHeight / CHUNK_SIZE);
                img.raycastTarget = raycastTarget;

                images[c, r] = img;
            }
        }

        return images;
    }

    private void CreateChunkImages(RectTransform parent)
    {
        chunkImages = CreateChunkImagesOnParent(parent, false);

        return;
    }

    public void CreateMirror(RectTransform parent)
    {
        CreateChunkImagesOnParent(parent, false);

        return;
    }

    /// <summary>
    /// Draws a spot of the material (pen or eraser) at the canvas position, on every chunk it reaches. The spot's values (its colour,
    /// position and radius) go in a property block, not on the material (see the fields above). Each chunk gets a quad covering it whole:
    /// the spot shaders pick their pixels by their position in the chunk against _CursorPos, as with the former Graphics.Blit.
    /// </summary>
    public void BlitSpot(Vector2 canvasPos, float radius, Material mat, Color color)
    {
        int minCol = Mathf.Max(0, Mathf.FloorToInt((canvasPos.x - radius) / CHUNK_SIZE));
        int maxCol = Mathf.Min(Cols - 1, Mathf.FloorToInt((canvasPos.x + radius) / CHUNK_SIZE));
        int minRow = Mathf.Max(0, Mathf.FloorToInt((canvasPos.y - radius) / CHUNK_SIZE));
        int maxRow = Mathf.Min(Rows - 1, Mathf.FloorToInt((canvasPos.y + radius) / CHUNK_SIZE));

        spotProperties.SetColor(ColorId, color);
        spotProperties.SetFloat(RadiusId, radius);

        for (int c = minCol; c <= maxCol; c++)
        {
            for (int r = minRow; r <= maxRow; r++)
            {
                Vector2 localPos = canvasPos - new Vector2(c * CHUNK_SIZE, r * CHUNK_SIZE);
                spotProperties.SetVector(CursorPosId, localPos);

                // One chunk per execution: each draw takes the property block's values of its own chunk.
                spotCommands.Clear();
                spotCommands.SetRenderTarget(chunks[c, r]);
                spotCommands.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.identity);
                spotCommands.DrawMesh(GetChunkQuad(), Matrix4x4.identity, mat, 0, 0, spotProperties);
                Graphics.ExecuteCommandBuffer(spotCommands);
            }
        }

        return;
    }

    /// <summary>
    /// Returns the quad covering a whole render target: clip space -1 ~ 1 (the view, projection and model matrices are identity), with both
    /// windings, so it is drawn whether or not the projection gets flipped for render textures (no face is culled away).
    /// </summary>
    private static Mesh GetChunkQuad()
    {
        if (chunkQuad != null)
            return chunkQuad;

        chunkQuad = new Mesh
        {
            name = "ChunkedCanvas.ChunkQuad",
            hideFlags = HideFlags.HideAndDontSave,
            vertices = new[]
            {
                new Vector3(-1.0f, -1.0f, 0.0f),
                new Vector3(1.0f, -1.0f, 0.0f),
                new Vector3(1.0f, 1.0f, 0.0f),
                new Vector3(-1.0f, 1.0f, 0.0f),
            },
            triangles = new[]
            {
                0, 1, 2, 0, 2, 3, // One winding,
                2, 1, 0, 3, 2, 0, // and the other.
            },
        };

        return chunkQuad;
    }

    /// <summary>
    /// Clears every chunk to transparent. Through a command buffer: it may run in the middle of Update (e.g. a new match), where it
    /// leaves RenderTexture.active untouched.
    /// </summary>
    public void Clear()
    {
        clearCommands.Clear();
        for (int c = 0; c < Cols; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                clearCommands.SetRenderTarget(chunks[c, r]);
                clearCommands.ClearRenderTarget(true, true, Color.clear);
            }
        }

        Graphics.ExecuteCommandBuffer(clearCommands);

        return;
    }

    public void Release()
    {
        clearCommands.Release();
        spotCommands.Release();

        for (int c = 0; c < Cols; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                if (chunks[c, r] != null)
                {
                    chunks[c, r].Release();
                    Object.Destroy(chunks[c, r]);
                }

                if (chunkImages != null && chunkImages[c, r] != null)
                    Object.Destroy(chunkImages[c, r].gameObject);
            }
        }

        return;
    }

} // end of class