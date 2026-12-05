using System.Collections.Generic;
using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// Pieces a construction front builds as it travels along world Z. Ahead of the front a piece is hidden; from the
    /// moment the front reaches its near end it is drawn in the construction material, cut off at the front (the
    /// material's <c>_BuildFront</c>); once the front has passed its far end it is back in its own materials. So a long
    /// piece draws in along its length instead of appearing whole. Without a construction material a piece appears
    /// whole once the front has passed its far end, so nothing ever stands ahead of the front. The front can also move
    /// back (a passage hidden again), and the pieces follow.
    /// </summary>
    public sealed class BuildCrossing
    {
        public static readonly int FrontId = Shader.PropertyToID("_BuildFront");

        public enum Stage { Hidden, Crossing, Built }

        private sealed class Piece
        {
            public GameObject Owner;
            public Renderer[] Renderers;
            public Material[][] Own;
            public MaterialPropertyBlock[] OwnBlocks;
            public float Near, Far;
            public Stage Stage = Stage.Built;
        }

        private readonly List<Piece> pieces = new List<Piece>();
        private readonly Material construction;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public BuildCrossing(Material construction) => this.construction = construction;

        public int Count => pieces.Count;

        /// <summary>Which stage a piece from <paramref name="near"/> to <paramref name="far"/> (world Z) is in with the front
        /// at <paramref name="front"/>.</summary>
        public static Stage StageAt(float front, float near, float far, bool drawsCrossing) =>
            front >= far ? Stage.Built : drawsCrossing && front >= near ? Stage.Crossing : Stage.Hidden;

        /// <summary>A renderer, hidden by switching it off, as the authored course pieces are.</summary>
        public void Add(Renderer renderer)
        {
            if (renderer != null) Add(null, new[] { renderer });
        }

        /// <summary>A whole object, hidden by deactivating it (its colliders with it), as the passage's kit is. Its
        /// extent is read now, so add it while it is active.</summary>
        public void Add(GameObject owner) => Add(owner, owner.GetComponentsInChildren<Renderer>(true));

        private void Add(GameObject owner, Renderer[] renderers)
        {
            var piece = new Piece { Owner = owner, Renderers = renderers, Own = new Material[renderers.Length][],
                OwnBlocks = new MaterialPropertyBlock[renderers.Length], Near = float.PositiveInfinity,
                Far = float.NegativeInfinity };
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].enabled && renderers[i].gameObject.activeInHierarchy) // only what is drawn has extent
                {
                    Bounds bounds = renderers[i].bounds;
                    piece.Near = Mathf.Min(piece.Near, bounds.min.z);
                    piece.Far = Mathf.Max(piece.Far, bounds.max.z);
                }
                piece.Own[i] = renderers[i].sharedMaterials;
                if (!renderers[i].HasPropertyBlock()) continue;
                piece.OwnBlocks[i] = new MaterialPropertyBlock();
                renderers[i].GetPropertyBlock(piece.OwnBlocks[i]);
            }
            if (piece.Near > piece.Far) piece.Near = piece.Far = owner != null ? owner.transform.position.z : 0f;
            pieces.Add(piece);
        }

        /// <summary>Every piece as the front at world Z <paramref name="front"/> leaves it.</summary>
        public void Sample(float front)
        {
            foreach (Piece piece in pieces)
            {
                Stage stage = StageAt(front, piece.Near, piece.Far, construction != null);
                if (stage != piece.Stage) Enter(piece, stage);
                if (stage != Stage.Crossing) continue;
                block.Clear();
                block.SetFloat(FrontId, front);
                foreach (Renderer part in piece.Renderers) if (part != null) part.SetPropertyBlock(block);
            }
        }

        /// <summary>Everything built and in its own materials.</summary>
        public void Complete() => Sample(float.PositiveInfinity);

        private void Enter(Piece piece, Stage stage)
        {
            bool shown = stage != Stage.Hidden;
            if (piece.Owner != null && piece.Owner.activeSelf != shown) piece.Owner.SetActive(shown);
            for (int i = 0; i < piece.Renderers.Length; i++)
            {
                Renderer part = piece.Renderers[i];
                if (part == null) continue;
                if (piece.Owner == null) part.enabled = shown;
                if (stage == Stage.Crossing)
                {
                    var built = new Material[piece.Own[i].Length];
                    for (int m = 0; m < built.Length; m++) built[m] = construction;
                    part.sharedMaterials = built;
                }
                else if (piece.Stage == Stage.Crossing)
                {
                    part.sharedMaterials = piece.Own[i];
                    part.SetPropertyBlock(piece.OwnBlocks[i]);
                }
            }
            piece.Stage = stage;
        }
    }
}
